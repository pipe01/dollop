use std::{collections::VecDeque, sync::Arc, time::Duration};

use serde::{Deserialize, Serialize};
use tauri::{AppHandle, Emitter};
use tokio::sync::{Mutex, Notify};
use tracing::{debug, error};

use crate::url_player::{self, UrlPlayer};

#[derive(Serialize, Deserialize, Clone, Debug)]
pub struct Track {
    pub id: String,
    pub url: String,
    pub duration: Duration,
}

pub struct PlayQueue {
    context: Vec<Track>,
    context_pos: usize,
    pub loop_context: bool,

    up_next: VecDeque<Track>,

    notify: Arc<Notify>,
}

impl PlayQueue {
    fn new(notify: Arc<Notify>) -> Self {
        Self {
            context: vec![],
            context_pos: 0,
            loop_context: false,
            up_next: VecDeque::new(),
            notify,
        }
    }

    fn peek(&self) -> Option<&Track> {
        self.up_next.back().or_else(|| {
            let mut index = self.context_pos + 1;
            if self.loop_context {
                index %= self.context.len();
            }

            self.context.get(index)
        })
    }

    pub fn clear(&mut self) {
        self.context.clear();
        self.context_pos = 0;
        self.up_next.clear();
    }

    fn dequeue(&mut self) -> Option<Track> {
        self.up_next.pop_back().or_else(|| {
            self.context_pos += 1;

            if self.context_pos == self.context.len() {
                if self.loop_context {
                    self.context_pos = 0;
                } else {
                    return None;
                }
            } else if self.context_pos > self.context.len() {
                return None;
            }

            Some(self.context[self.context_pos].clone())
        })
    }

    pub fn context_pos(&self) -> usize {
        self.context_pos
    }
    pub fn set_context_pos(&mut self, pos: usize) {
        self.context_pos = pos.clamp(0, self.context.len() - 1);

        if self.peek().is_some() {
            self.notify.notify_one();
        }
    }

    pub fn enqueue_next(&mut self, track: Track) {
        self.up_next.push_front(track);
        self.notify.notify_one();
    }
}

#[derive(Serialize, Deserialize, Clone, Debug)]
pub enum PlayerAction {
    Play,
    Pause,
    Previous,
    Next,
    SetVolume(f32),
    Enqueue(Track),
}

#[derive(Serialize, Clone)]
pub struct State {
    current_track: Option<Track>,

    #[serde(flatten)]
    inner_state: url_player::State,
}

#[derive(Clone)]
pub struct QueuePlayer {
    app: AppHandle,
    player: Arc<UrlPlayer>,

    queue: Arc<Mutex<PlayQueue>>,
    queue_notify: Arc<Notify>,
    current_track: Arc<std::sync::Mutex<Option<Track>>>,
}

impl QueuePlayer {
    pub fn new(app: AppHandle, http_client: reqwest::Client) -> Self {
        let queue_notify = Arc::new(Notify::new());

        let inst = Self {
            app,
            player: Arc::new(UrlPlayer::new(http_client.clone())),
            queue: Arc::new(Mutex::new(PlayQueue::new(queue_notify.clone()))),
            queue_notify,
            current_track: Arc::new(std::sync::Mutex::new(None)),
        };
        inst.start_loop();
        inst
    }

    pub fn stop(&self) {
        self.player.player().stop();
    }

    pub async fn enqueue(&self, track: Track) {
        let mut queue = self.queue.lock().await;

        queue.enqueue_next(track.clone());

        debug!(track.id, "Queued track");

        let _ = self.app.emit("track-queued", track);
    }

    fn start_loop(&self) {
        let this = self.clone();

        debug!("Starting queue player loop");

        tokio::spawn(async move {
            loop {
                debug!("Waiting for next track");
                *this.current_track.lock().unwrap() = None;

                let next = loop {
                    let next = this.queue.lock().await.dequeue();
                    if let Some(next) = next {
                        break next;
                    } else {
                        this.queue_notify.notified().await;
                    }
                };

                debug!(next.id, "Got track");

                *this.current_track.lock().unwrap() = Some(next.clone());

                let _ = this.app.emit("track-started", next.clone());

                if let Err(e) = this.player.play_url(next.url.as_str()).await {
                    error!("play_url failed: {e}");
                    continue;
                }
                this.player.sleep_until_end().await;
            }
        });
    }

    fn send_updated_state(&self) -> Result<(), impl std::error::Error> {
        self.app.emit("player-state", self.player.state())
    }

    pub fn state(&self) -> State {
        State {
            current_track: self.current_track.lock().unwrap().clone(),
            inner_state: self.player.state(),
        }
    }

    pub async fn do_action(&self, action: PlayerAction) {
        debug!("Performing player action");

        match action {
            PlayerAction::Play => self.player.player().play(),
            PlayerAction::Pause => self.player.player().pause(),
            PlayerAction::Previous => {}
            PlayerAction::Next => {}
            PlayerAction::Enqueue(track) => self.enqueue(track).await,
            PlayerAction::SetVolume(vol) => self.player.player().set_volume(vol),
        }

        self.send_updated_state().unwrap();
    }
}
