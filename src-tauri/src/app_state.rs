use std::{
    process,
    sync::{Arc, Mutex},
};

use serde::Serialize;
use tauri::{AppHandle, Emitter};
use thiserror::Error;
use tracing::debug;

use crate::{
    jellyfin::{Jellyfin, JellyfinError},
    library::{Library, LibraryError},
    mpris_player::{MprisWrapper, f32_to_time},
    queue_player::{Event, QueuePlayer},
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
}

impl Serialize for AppError {
    fn serialize<S>(&self, serializer: S) -> Result<S::Ok, S::Error>
    where
        S: serde::Serializer,
    {
        serializer.serialize_str(self.to_string().as_ref())
    }
}

enum InnerState {
    LoggedOut,
    LoggedIn(
        Arc<Jellyfin>,
        Arc<Mutex<QueuePlayer>>,
        Arc<tokio::sync::Mutex<Library>>,
    ),
}

pub struct AppState {
    app: AppHandle,
    inner: InnerState,

    pub settings: SettingsContainer,
}

impl AppState {
    pub fn new(app: AppHandle) -> Self {
        Self {
            app,
            inner: InnerState::LoggedOut,
            settings: SettingsContainer::new(),
        }
    }

    pub fn jellyfin(&self) -> Option<&Jellyfin> {
        match &self.inner {
            InnerState::LoggedIn(j, _, _) => Some(j),
            _ => None,
        }
    }

    pub fn player(&self) -> Option<&Arc<Mutex<QueuePlayer>>> {
        match &self.inner {
            InnerState::LoggedIn(_, player, _) => Some(player),
            _ => None,
        }
    }

    pub fn library(&self) -> Option<Arc<tokio::sync::Mutex<Library>>> {
        match &self.inner {
            InnerState::LoggedIn(_, _, library) => Some(library.clone()),
            _ => None,
        }
    }

    pub async fn check_saved_auth(&mut self) -> Result<bool, AppError> {
        if self.settings.base_url.is_empty() || self.settings.api_key.is_empty() {
            return Ok(false);
        }

        let mut client = Jellyfin::new(self.settings.base_url.clone());

        client
            .set_access_token(self.settings.api_key.clone())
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
        if let InnerState::LoggedOut = self.inner {
        } else {
            return Err(AppError::AlreadyLoggedIn);
        }

        let mut client = Jellyfin::new(base_url.clone());

        let token = client.log_in_username(username, password).await?;

        self.settings.base_url = base_url.clone();
        self.settings.api_key = token;
        self.settings.save();

        self.set_auth(client);

        Ok(())
    }

    fn set_auth(&mut self, client: Jellyfin) {
        let base_url = client.base_url().clone();
        let client = Arc::new(client);

        let library = Arc::new(tokio::sync::Mutex::new(Library::new(client.clone())));
        let player = Arc::new(Mutex::new(QueuePlayer::new(
            base_url.clone(),
            client.http_client().clone(),
        )));

        {
            let player = player.clone();
            let app = self.app.clone();
            let library = library.clone();

            tokio::spawn(async move {
                debug!("Starting mpris server");

                let suffix = format!("Dollop{}", process::id());

                let server = mpris_server::Server::new(&suffix, MprisWrapper::new(player.clone()))
                    .await
                    .expect("failed to run mpris server");

                let mut events = player.lock().unwrap().events();

                loop {
                    let event = events.recv().await.unwrap();

                    match event {
                        Event::StateUpdate(state) => {
                            app.emit("player-state", &state).unwrap();

                            // TODO: maybe run dbus updates in the background

                            let album = match &state.current_track {
                                Some(song) => {
                                    let mut library = library.lock().await;
                                    let album = library.albums().lookup(&song.album_id);

                                    album.cloned()
                                }
                                _ => None,
                            };
                            let art_url = state.current_track.as_ref().map(|s| {
                                format!("{}/Items/{}/Images/Primary", base_url.clone(), s.id.1)
                            });
                            let changes = server.imp().update(&state, album, art_url);

                            let _ = server.properties_changed(changes).await;
                            let _ = server
                                .emit(mpris_server::Signal::Seeked {
                                    position: f32_to_time(state.position),
                                })
                                .await;
                        }
                    }
                }
            });
        }

        self.inner = InnerState::LoggedIn(client, player, library);
    }

    pub fn log_out(&mut self) {
        self.inner = InnerState::LoggedOut;
    }
}
