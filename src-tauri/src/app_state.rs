use serde::Serialize;
use tauri::AppHandle;
use thiserror::Error;
use tokio::sync::mpsc;

use crate::{
    jellyfin::{Jellyfin, JellyfinError},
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
}

impl Serialize for AppError {
    fn serialize<S>(&self, serializer: S) -> Result<S::Ok, S::Error>
    where
        S: serde::Serializer,
    {
        serializer.serialize_str(self.to_string().as_ref())
    }
}
pub struct AppState {
    app: AppHandle,
    jellyfin: Option<Jellyfin>,

    player: Option<QueuePlayer>,
}

impl AppState {
    pub fn new(app: AppHandle) -> Self {
        Self {
            app,
            jellyfin: None,
            player: None,
        }
    }

    pub fn jellyfin(&self) -> Option<&Jellyfin> {
        self.jellyfin.as_ref()
    }

    pub fn player(&mut self) -> Option<&QueuePlayer> {
        if self.player.is_some() {
            self.player.as_ref()
        } else if let Some(jellyfin) = &self.jellyfin {
            self.player = Some(QueuePlayer::new(
                self.app.clone(),
                jellyfin.http_client().clone(),
            ));
            self.player.as_ref()
        } else {
            None
        }
    }

    pub async fn log_in(
        &mut self,
        base_url: String,
        username: String,
        password: String,
    ) -> Result<(), AppError> {
        if self.jellyfin.is_some() {
            return Err(AppError::AlreadyLoggedIn);
        }

        let mut client = Jellyfin::new(base_url);

        client.log_in_username(username, password).await?;

        self.jellyfin = Some(client);

        Ok(())
    }

    pub fn log_out(&mut self) {
        self.jellyfin = None;
    }
}
