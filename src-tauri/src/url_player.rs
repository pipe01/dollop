use std::sync::Arc;
use std::time::Duration;

use rodio::Decoder;
use rodio::{DeviceSinkBuilder, MixerDeviceSink, Player};
use serde::Serialize;
use stream_download::http::HttpStream;
use stream_download::{StreamDownload, storage::memory::MemoryStorageProvider};
use tracing::debug;

#[derive(Serialize)]
pub struct State {
    pub playing: bool,
    pub position: f32,
    pub volume: f32,
}

/// Low level player, it simply plays a URL from start to finish.
pub struct UrlPlayer {
    player: Arc<Player>,
    _sink: MixerDeviceSink, // Must not drop in order to keep streams playing
    http_client: reqwest::Client,
}

impl UrlPlayer {
    pub fn new(http_client: reqwest::Client) -> Self {
        let sink = DeviceSinkBuilder::open_default_sink().unwrap();
        let player = Arc::new(Player::connect_new(sink.mixer()));

        Self {
            player,
            _sink: sink,
            http_client,
        }
    }

    pub async fn play_url(&self, url: &str) -> Result<(), Box<dyn std::error::Error>> {
        self.player.clear();
        self.player.play();
        self.player.set_volume(0.1);

        let stream = HttpStream::new(self.http_client.clone(), url.parse().unwrap()).await?;

        debug!(url, "Initiating stream download");

        let reader = StreamDownload::from_stream(
            stream,
            MemoryStorageProvider,
            stream_download::Settings::default(),
        )
        .await?;

        let player = self.player.clone();
        tokio::task::spawn_blocking(move || {
            let source = Decoder::new(reader).unwrap();
            player.append(source);
        })
        .await?;

        Ok(())
    }

    pub fn set_volume(&self, volume: f32) {
        self.player.set_volume(volume);
    }

    pub fn state(&self) -> State {
        State {
            playing: !self.player.is_paused(),
            position: self.player.get_pos().as_secs_f32(),
            volume: self.player.volume(),
        }
    }

    pub fn pause(&self) {
        self.player.pause();
    }

    pub fn play(&self) {
        self.player.play();
    }

    pub async fn sleep_until_end(&self) {
        let player = self.player.clone();
        tokio::task::spawn_blocking(move || {
            player.sleep_until_end();
        })
        .await
        .unwrap();
    }
}
