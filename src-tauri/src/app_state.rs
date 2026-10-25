use std::{
    sync::{Arc, Mutex},
    time::{Duration, Instant},
};

use jellyfin_api::{PlaybackProgressInfo, PlaybackStartInfo, PlaybackStopInfo};
use serde::Serialize;
use tauri::{AppHandle, Emitter};
use thiserror::Error;
use tracing::{debug, error};

use crate::{
    jellyfin::{Jellyfin, JellyfinError},
    library::{Library, LibraryError},
    mpris_player::{MprisWrapper, f32_to_time},
    player::{Event, LoadState, QueuePlayer},
    settings::SettingsContainer,
};

#[derive(Error, Debug)]
pub enum AppError {
    #[error("Already logged in")]
    AlreadyLoggedIn,
    #[error("Jellyfin error: {0}")]
    JellyfinError(#[from] JellyfinError),
    #[error("HTTP error: {0}")]
    HttpError(#[from] reqwest::Error),
    #[error("Streaming error: {0}")]
    StreamError(#[from] stream_download::http::HttpStreamError<reqwest::Client>),
    #[error("Library error: {0}")]
    LibraryError(#[from] LibraryError),
    #[error("Missing song: {0}")]
    MissingSong(String),
    #[error("Request timed out")]
    Timeout,
    #[error("IO error: {0}")]
    IOError(#[from] std::io::Error),
}

impl Serialize for AppError {
    fn serialize<S>(&self, serializer: S) -> Result<S::Ok, S::Error>
    where
        S: serde::Serializer,
    {
        serializer.serialize_str(self.to_string().as_ref())
    }
}

#[derive(Clone)]
struct InnerState {
    jellyfin: Arc<Jellyfin>,
    player: Arc<Mutex<QueuePlayer>>,
    library: Arc<tokio::sync::RwLock<Library>>,
}

pub struct AppState {
    app: AppHandle,
    enable_mpris: bool,
    enable_sessions: bool,
    inner: Option<InnerState>,

    pub settings: SettingsContainer,
}

impl AppState {
    pub fn new(app: AppHandle, enable_mpris: bool, enable_sessions: bool) -> Self {
        Self {
            app,
            enable_mpris,
            enable_sessions,
            inner: None,
            settings: SettingsContainer::new(),
        }
    }

    pub fn jellyfin(&self) -> Option<&Jellyfin> {
        self.inner.as_ref().map(|s| &*s.jellyfin)
    }

    pub fn player(&self) -> Option<&Mutex<QueuePlayer>> {
        self.inner.as_ref().map(|s| &*s.player)
    }

    pub fn library(&self) -> Option<&tokio::sync::RwLock<Library>> {
        self.inner.as_ref().map(|s| &*s.library)
    }

    pub async fn check_saved_auth(&mut self) -> Result<bool, AppError> {
        if self.settings.base_url.is_none() || self.settings.api_key.is_none() {
            return Ok(false);
        }

        let mut client = Jellyfin::new(self.settings.base_url.as_ref().unwrap().clone());

        client
            .set_access_token(self.settings.api_key.as_ref().unwrap().clone())
            .await?;

        self.set_auth(client);

        Ok(true)
    }

    pub async fn log_in(
        &mut self,
        base_url: String,
        username: String,
        password: String,
    ) -> Result<(), AppError> {
        if self.inner.is_some() {
            return Err(AppError::AlreadyLoggedIn);
        }

        let mut client = Jellyfin::new(base_url.clone());

        let token = client.log_in_username(username, password).await?;

        self.settings.base_url = Some(base_url.clone());
        self.settings.api_key = Some(token);
        self.settings.save();

        self.set_auth(client);

        Ok(())
    }

    fn set_auth(&mut self, client: Jellyfin) {
        let base_url = client.base_url().clone();
        let client = Arc::new(client);

        let library = Arc::new(tokio::sync::RwLock::new(Library::new(client.clone())));
        let player = Arc::new(Mutex::new(QueuePlayer::new(
            base_url.clone(),
            client.http_client().clone(),
        )));

        self.inner = Some(InnerState {
            jellyfin: client,
            player,
            library,
        });

        if self.enable_mpris {
            self.start_mpris();
        }
        if self.enable_sessions {
            self.start_jellyfin_session_update();
        }
        self.start_emit();
    }

    fn start_mpris(&self) {
        let InnerState {
            jellyfin,
            player,
            library,
        } = self.inner.clone().unwrap();

        tokio::spawn(async move {
            debug!("Starting mpris server");

            let server = mpris_server::Server::new("Dollop", MprisWrapper::new(player.clone()))
                .await
                .expect("failed to run mpris server");

            let mut events = player.lock().unwrap().events();

            loop {
                let event = events.recv().await.unwrap();

                match event {
                    Event::StateUpdate(state) => {
                        let album = match &state.current_track {
                            Some(song) => {
                                let library = library.read().await;
                                let albums_list = library.albums_list.read().await;
                                let album = albums_list.lookup(&song.album_id);

                                album.cloned()
                            }
                            _ => None,
                        };
                        let art_url = state.current_track.as_ref().map(|s| {
                            format!(
                                "{}/Items/{}/Images/Primary",
                                jellyfin.base_url().clone(),
                                s.id.1
                            )
                        });
                        let changes = server.imp().update(&state, album, art_url);

                        let _ = server.properties_changed(changes).await;
                    }
                    Event::PositionUpdate(pos) => {
                        server.imp().update_position(pos);

                        let _ = server
                            .emit(mpris_server::Signal::Seeked {
                                position: f32_to_time(pos),
                            })
                            .await;
                    }
                }
            }
        });
    }

    fn start_emit(&self) {
        let InnerState {
            jellyfin: _,
            player,
            library: _,
        } = self.inner.clone().unwrap();
        let app = self.app.clone();

        tokio::spawn(async move {
            debug!("Starting event emit loop");

            let mut events = player.lock().unwrap().events();

            loop {
                let event = events.recv().await.unwrap();

                match event {
                    Event::StateUpdate(state) => {
                        app.emit("player-state", &state).unwrap();

                        if let LoadState::Prefetching = state.load_state {
                            app.emit("playback-position", 0.0).unwrap();
                        }
                    }
                    Event::PositionUpdate(pos) => {
                        app.emit("playback-position", pos).unwrap();
                    }
                }
            }
        });
    }

    fn start_jellyfin_session_update(&self) {
        let InnerState {
            jellyfin,
            player,
            library: _,
        } = self.inner.clone().unwrap();

        tokio::spawn(async move {
            debug!("Starting jellyfin session update loop");

            let mut events = player.lock().unwrap().events();
            let mut last_event_sent: Option<Instant> = None;
            let mut last_song_id: Option<uuid::Uuid> = None;

            let mut state_changed = false;

            loop {
                let time_since_update = last_event_sent.map(|t| Instant::now().duration_since(t));

                // Send update if:
                //   - we've never sent one, or
                //   - the state has changed and more than 1 second has elapsed since last update, or
                //   - the state hasn't changed and more than 10 seconds have elapsed since last update

                if last_event_sent.is_none()
                    || time_since_update.unwrap()
                        >= Duration::from_secs(if state_changed { 1 } else { 10 })
                {
                    state_changed = false;

                    let state = player.lock().unwrap().state.current();
                    let current_song_id = state
                        .current_track
                        .map(|s| uuid::Uuid::parse_str(&s.id.1).unwrap());

                    let (send_stop, send_progress, send_start) =
                        match (last_song_id, current_song_id) {
                            (None, Some(_)) => (false, false, true),
                            (Some(_), None) => (true, false, false),
                            (Some(a), Some(b)) => {
                                if a != b {
                                    (true, false, true)
                                } else {
                                    (false, true, false)
                                }
                            }
                            _ => (false, false, false),
                        };

                    let position_ticks = (player.lock().unwrap().position() * 10_000_000.0) as i64;

                    if send_stop {
                        debug!("Sending jellyfin session stop");

                        let _ = jellyfin
                            .client()
                            .report_playback_stopped(Some(PlaybackStopInfo {
                                item_id: Some(last_song_id.unwrap()),
                                ..Default::default()
                            }))
                            .await
                            .inspect_err(|err| {
                                error!(?err, "Failed to send jellyfin session stop")
                            });
                    }
                    if send_start {
                        debug!("Sending jellyfin session start");

                        let _ = jellyfin
                            .client()
                            .report_playback_start(Some(PlaybackStartInfo {
                                item_id: Some(current_song_id.unwrap()),
                                ..Default::default()
                            }))
                            .await
                            .inspect_err(|err| {
                                error!(?err, "Failed to send jellyfin session start")
                            });
                    }
                    if send_progress {
                        debug!("Sending jellyfin session progress");

                        let _ = jellyfin
                            .client()
                            .report_playback_progress(Some(PlaybackProgressInfo {
                                item_id: Some(current_song_id.unwrap()),
                                position_ticks: Some(Some(position_ticks)),
                                is_paused: Some(!state.playing),
                                is_muted: Some(state.volume < 0.001),
                                ..Default::default()
                            }))
                            .await
                            .inspect_err(|err| {
                                error!(?err, "Failed to send jellyfin session progress")
                            });
                    }

                    last_song_id = current_song_id;
                    last_event_sent = Some(Instant::now());
                }

                tokio::select! {
                    _ = tokio::time::sleep(Duration::from_secs(2)) => {}
                    _ = events.recv() => state_changed = true
                }
            }
        });
    }

    pub fn log_out(&mut self) {
        self.settings.base_url = None;
        self.settings.api_key = None;
        self.settings.save();

        self.inner = None;
    }
}
