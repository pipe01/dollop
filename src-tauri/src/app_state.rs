use std::sync::Arc;

use serde::Serialize;
use tauri::AppHandle;
use thiserror::Error;

use crate::{
    jellyfin::{Jellyfin, JellyfinError},
    library::{Library, LibraryError},
    queue_player::QueuePlayer,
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
    LoggedIn(Arc<Jellyfin>, QueuePlayer, Library),
}

pub struct AppState {
    app: AppHandle,
    inner: InnerState,
}

impl AppState {
    pub fn new(app: AppHandle) -> Self {
        Self {
            app,
            inner: InnerState::LoggedOut,
        }
    }

    pub fn jellyfin(&self) -> Option<&Jellyfin> {
        match &self.inner {
            InnerState::LoggedIn(j, _, _) => Some(j),
            _ => None,
        }
    }

    pub fn player(&self) -> Option<&QueuePlayer> {
        match &self.inner {
            InnerState::LoggedIn(_, player, _) => Some(player),
            _ => None,
        }
    }

    pub fn library(&self) -> Option<&Library> {
        match &self.inner {
            InnerState::LoggedIn(_, _, library) => Some(library),
            _ => None,
        }
    }
    pub fn library_mut(&mut self) -> Option<&mut Library> {
        match &mut self.inner {
            InnerState::LoggedIn(_, _, library) => Some(library),
            _ => None,
        }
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

        client.log_in_username(username, password).await?;

        let client = Arc::new(client);

        let player = QueuePlayer::new(self.app.clone(), base_url, client.http_client().clone());
        let library = Library::new(client.clone());

        self.inner = InnerState::LoggedIn(client, player, library);

        Ok(())
    }

    pub fn log_out(&mut self) {
        self.inner = InnerState::LoggedOut;
    }
}
