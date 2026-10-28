use std::{
    collections::VecDeque,
    sync::{Arc, Mutex, RwLock},
    time::Duration,
};

use rodio::Source;
use serde::{Deserialize, Serialize};
use stream_download::{StreamDownload, StreamPhase, http::HttpStream};
use tokio::sync::{Notify, broadcast};
use tokio_util::sync::CancellationToken;
use tracing::{debug, error, instrument, trace, warn};

use crate::{
    cached_storage::{CacheKey, CachedOrStream, CachedStorage},
    library::{GlobalItemId, Song},
};

pub struct PlayQueue {
    context: Vec<Song>,
    next_context_pos: usize,
    pub loop_context: bool,

    up_next: VecDeque<Song>,

    notify: Arc<Notify>,
}

impl PlayQueue {
    fn new(notify: Arc<Notify>) -> Self {
        Self {
            context: vec![],
            next_context_pos: 0,
            loop_context: false,
            up_next: VecDeque::new(),
            notify,
        }
    }

    fn has_next(&self) -> bool {
        !self.up_next.is_empty() || self.loop_context || self.next_context_pos < self.context.len()
    }

    pub fn clear(&mut self) {
        self.context.clear();
        self.next_context_pos = 0;
        self.up_next.clear();
    }

    #[instrument(skip(self), ret)]
    fn next(&mut self) -> Option<(Song, bool)> {
        debug!(
            next = self.next_context_pos,
            has_queued = !self.up_next.is_empty(),
            "Getting next track"
        );

        self.up_next.pop_back().map(|s| (s, true)).or_else(|| {
            if self.context.is_empty() {
                debug!("Context was empty");

                return None;
            }

            let current = self.next_context_pos;

            let (current, should_play) = if current >= self.context.len() {
                debug!(loop = self.loop_context, "Current position greater than length, resetting to start");

                // Reset context back to the start but don't start playing the song if looping is disabled
                (0, self.loop_context)
            } else {
                (current, true)
            };

            self.next_context_pos = current + 1;

            Some((self.context[current].clone(), should_play))
        })
    }

    pub fn set_context(&mut self, context: Vec<Song>, starting_pos: usize) {
        self.context = context;
        self.set_context_pos(starting_pos);
    }

    pub fn set_context_pos(&mut self, pos: usize) {
        self.next_context_pos = pos.clamp(0, self.context.len() - 1);

        if self.has_next() {
            self.notify.notify_one();
        }
    }

    pub fn enqueue_next(&mut self, track: Song) {
        self.up_next.push_front(track);
        self.notify.notify_one();
    }
}

struct AudioPlayer {
    player: Arc<rodio::Player>,
    _sink: rodio::MixerDeviceSink, // Must not drop in order to keep streams playing
    http_client: reqwest::Client,
    linear_volume: RwLock<f32>,
    state: StateContainer,

    cache: CachedStorage,

    download_cancel: Arc<Mutex<Option<CancellationToken>>>,
}

impl AudioPlayer {
    fn new(http_client: reqwest::Client, state: StateContainer) -> Self {
        let sink = rodio::DeviceSinkBuilder::open_default_sink().unwrap();
        let player = Arc::new(rodio::Player::connect_new(sink.mixer()));

        let inst = Self {
            player,
            _sink: sink,
            http_client,
            linear_volume: RwLock::new(0.0),
            state,
            cache: CachedStorage::new(),
            download_cancel: Arc::new(Mutex::new(None)),
        };
        inst.set_volume(0.5);
        inst
    }

    async fn play_url(&self, url: &str) -> Result<bool, Box<dyn std::error::Error>> {
        self.player.clear();
        self.state.update(|s| s.load_state = LoadState::Prefetching);

        let cache_key = CacheKey {
            song_id: url.to_string(),
        };
        let cached_file = self.cache.get_cached(cache_key.clone());

        let cancel = CancellationToken::new();
        let reader = match cached_file {
            Some(file) => {
                debug!(url, "Found cached download");

                self.state.update(|s| s.load_state = LoadState::Loaded);

                CachedOrStream::Cached(file)
            }
            None => {
                debug!(url, "Creating stream");

                let stream =
                    HttpStream::new(self.http_client.clone(), url.parse().unwrap()).await?;

                debug!("Initiating stream download");

                *self.download_cancel.lock().unwrap() = Some(cancel.clone());

                let state = self.state.clone();
                let cancel = cancel.clone();

                debug!("Creating stream reader");

                let mut storage = self.cache.get_storage_provider(cache_key);

                let downloader = StreamDownload::from_stream(
                    stream,
                    storage.clone(),
                    stream_download::Settings::default()
                        .cancellation_token(cancel)
                        .on_progress(move |_, stream_state, _| {
                            state.update(|s| {
                                trace!(phase = ?stream_state.phase, "download");

                                s.load_state = match stream_state.phase {
                                    StreamPhase::Complete => {
                                        let _ = storage.commit().inspect_err(|err| {
                                            error!(?err, "Failed to commit cached song");
                                        });

                                        LoadState::Loaded
                                    }
                                    StreamPhase::Downloading { .. } => LoadState::Downloading,
                                    StreamPhase::Prefetching { .. } => LoadState::Prefetching,
                                    _ => unreachable!(),
                                };
                            });
                        }),
                )
                .await?;

                CachedOrStream::Stream(downloader)
            }
        };

        let success = {
            let player = self.player.clone();
            let state = self.state.clone();

            tokio::task::spawn_blocking(move || {
                let result = rodio::Decoder::builder()
                    .with_data(reader)
                    .with_seekable(true)
                    .build();

                match result {
                    Ok(source) => {
                        player.append(source.speed(1.0));
                        true
                    }
                    Err(err) => {
                        if !cancel.is_cancelled() {
                            error!(?err, "Failed to decode stream");
                        } else {
                            debug!(?err, "Stream decode failed, presumably because of cancel");
                        }
                        player.stop();

                        state.update(|s| s.load_state = LoadState::None);
                        false
                    }
                }
            })
            .await?
        };

        let _ = self.player.try_seek(Duration::ZERO);

        Ok(success)
    }

    async fn sleep_until_end(&self) {
        let player = self.player.clone();
        tokio::task::spawn_blocking(move || {
            player.sleep_until_end();
        })
        .await
        .unwrap();
    }

    fn set_volume(&self, volume: f32) {
        *self.linear_volume.write().unwrap() = volume;

        // https://www.dr-lex.be/info-stuff/implement-a-volume-control.html
        let mut amplitude = 3.1623 * 10f32.powf(-3.0) * (5.757 * volume).exp();

        if volume < 0.1 {
            amplitude *= volume * 10.0;
        }

        self.player.set_volume(amplitude);
    }

    fn cancel_download(&self) {
        debug!("Cancelling audio download");

        if let Some(token) = self.download_cancel.lock().unwrap().as_ref() {
            token.cancel();

            self.state.update(|s| s.load_state = LoadState::None);
        }
    }
}

#[derive(Serialize, Deserialize, Clone, Debug)]
pub enum Action {
    Play,
    Pause,
    PlayPause,
    Previous,
    Next,
    SetLoop(bool),
    SetVolume(f32),
    SetPosition(f32),
    Stop,
}

#[derive(Serialize, Clone, Copy, Debug, Default, PartialEq, Eq)]
pub enum LoadState {
    #[default]
    None,
    Loaded,
    Prefetching,
    Downloading,
}

#[derive(Serialize, Clone, Debug, PartialEq)]
pub struct State {
    pub current_track: Option<Song>,
    pub current_context: Option<GlobalItemId>,
    pub playing: bool,
    pub has_next: bool,
    pub is_looping: bool,
    pub volume: f32,
    pub load_state: LoadState,
}

impl Default for State {
    fn default() -> Self {
        Self {
            current_track: Default::default(),
            current_context: Default::default(),
            playing: Default::default(),
            has_next: Default::default(),
            is_looping: Default::default(),
            volume: 0.5,
            load_state: Default::default(),
        }
    }
}

#[derive(Clone)]
pub struct StateContainer {
    current: Arc<Mutex<State>>,
    notifier: broadcast::Sender<Event>,
}

impl StateContainer {
    fn new(notifier: broadcast::Sender<Event>) -> Self {
        Self {
            current: Arc::new(Mutex::new(State::default())),
            notifier,
        }
    }

    fn update<F: FnOnce(&mut State)>(&self, updater: F) {
        let mut state = self.current.lock().unwrap();

        let mut new_state = state.clone();
        updater(&mut new_state);

        if new_state != *state {
            *state = new_state;

            debug!(?state, "Updated state");

            let _ = self
                .notifier
                .send(Event::StateUpdate(state.clone()))
                .inspect_err(|err| warn!(?err, "Failed to send state update"));
        }
    }

    pub fn current(&self) -> State {
        self.current.lock().unwrap().clone()
    }
}

#[derive(Clone, Debug)]
pub enum Event {
    StateUpdate(State),
    PositionUpdate(f32),
}

#[derive(Clone)]
pub struct QueuePlayer {
    events: broadcast::Sender<Event>,
    base_url: String,
    audio: Arc<AudioPlayer>,

    queue: Arc<std::sync::Mutex<PlayQueue>>,
    queue_notify: Arc<Notify>,
    current_track: Arc<std::sync::Mutex<Option<Song>>>,

    pub state: StateContainer,
}

impl QueuePlayer {
    pub fn new(base_url: String, http_client: reqwest::Client) -> Self {
        let queue_notify = Arc::new(Notify::new());

        let (tx, _) = broadcast::channel(10);
        let state = StateContainer::new(tx.clone());

        let inst = Self {
            events: tx,
            base_url,
            audio: Arc::new(AudioPlayer::new(http_client.clone(), state.clone())),
            queue: Arc::new(std::sync::Mutex::new(PlayQueue::new(queue_notify.clone()))),
            queue_notify,
            current_track: Arc::new(std::sync::Mutex::new(None)),
            state,
        };
        inst.start_loop();
        inst
    }

    #[instrument(skip(self))]
    fn start_loop(&self) {
        let this = self.clone();

        debug!("Starting queue player loop");

        tokio::spawn(async move {
            loop {
                debug!("Player loop start");

                *this.current_track.lock().unwrap() = None;
                this.state.update(|s| s.current_track = None);

                // Get next song, waiting if necessary
                let (next, should_play) = loop {
                    let next = this.queue.lock().unwrap().next();
                    if let Some(next) = next {
                        break next;
                    } else {
                        debug!("Waiting for next track");

                        this.queue_notify.notified().await;
                    }
                };

                debug!(id = ?next.id, play = should_play, "Got track");

                this.state.update(|s| s.current_track = Some(next.clone()));

                let url = format!("{}/Audio/{}/stream", this.base_url.clone(), next.id.1);
                let success = match this.audio.play_url(url.as_str()).await {
                    Err(e) => {
                        error!("play_url failed: {e}");
                        continue;
                    }
                    Ok(s) => s,
                };

                if success {
                    this.do_action(if should_play {
                        Action::Play
                    } else {
                        Action::Pause
                    });

                    debug!("Sleeping until track end");
                    this.audio.sleep_until_end().await;

                    debug!("Track ended");
                } else {
                    debug!("Failed to start track play");
                }
            }
        });
    }

    pub fn events(&self) -> broadcast::Receiver<Event> {
        self.events.subscribe()
    }

    #[instrument(skip(self))]
    pub fn stop(&self) {
        self.queue.lock().unwrap().clear();
        self.audio.player.stop();
    }

    #[instrument(skip(self))]
    pub fn enqueue(&self, track: &Song) {
        let mut queue = self.queue.lock().unwrap();

        queue.enqueue_next(track.clone());
    }

    fn send_position_update(&self) {
        let _ = self.events.send(Event::PositionUpdate(
            self.audio.player.get_pos().as_secs_f32(),
        ));
    }

    fn set_play(&self, play: bool) {
        if play {
            self.audio.player.play();
        } else {
            self.audio.player.pause();
        }

        self.state.update(|s| s.playing = play);
        self.send_position_update();
    }

    #[instrument(skip(self))]
    pub fn do_action(&self, action: Action) {
        debug!("Performing player action");

        match action {
            Action::Play => self.set_play(true),
            Action::Pause => self.set_play(false),
            Action::PlayPause => self.set_play(self.audio.player.is_paused()),
            Action::Previous => {}
            Action::Next => {
                self.audio.cancel_download();
                self.audio.player.stop();
            }
            Action::SetLoop(l) => {
                self.queue.lock().unwrap().loop_context = l;
                self.state.update(|s| s.is_looping = l);
            }
            Action::SetVolume(vol) => {
                self.audio.set_volume(vol);
                self.state.update(|s| s.volume = vol);
            }
            Action::SetPosition(pos) => {
                let res = self.audio.player.try_seek(Duration::from_secs_f32(pos));
                if let Err(err) = res {
                    error!(err = err.to_string(), "Failed to seek");
                }

                self.send_position_update();
            }
            Action::Stop => {
                self.queue.lock().unwrap().clear();
                self.audio.cancel_download();
                self.audio.player.stop();
            }
        }
    }

    pub fn set_context(&self, context: Vec<Song>, context_id: GlobalItemId, starting_pos: usize) {
        debug!(
            count = context.len(),
            id = %context_id,
            start = starting_pos,
            "Set queue context"
        );

        self.state.update(|s| s.current_context = Some(context_id));

        self.queue
            .lock()
            .unwrap()
            .set_context(context, starting_pos);
    }

    pub fn position(&self) -> f32 {
        self.audio.player.get_pos().as_secs_f32()
    }
}
