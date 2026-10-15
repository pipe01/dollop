use std::{
    collections::VecDeque,
    sync::{Arc, Mutex},
    time::Duration,
};

use serde::Serialize;
use tauri::{AppHandle, Emitter};
use tracing::error;

use crate::url_player::{self, UrlPlayer};

#[derive(Serialize, Clone)]
pub struct QueuedTrack {
    pub id: String,
    pub url: String,
    pub duration: Duration,
}

struct State {
    queue: VecDeque<QueuedTrack>,
    running: bool,
}

#[derive(Serialize, Clone)]
pub enum PlayerEvent {
    TrackQueued(QueuedTrack),
    PlayingTrack(QueuedTrack),
    State(url_player::State),
}

pub struct QueuePlayer {
    app: AppHandle,
    player: Arc<UrlPlayer>,
    state: Arc<Mutex<State>>,
}

impl QueuePlayer {
    pub fn new(app: AppHandle, http_client: reqwest::Client) -> Self {
        let inst = Self {
            app,
            player: Arc::new(UrlPlayer::new(http_client.clone())),
            state: Arc::new(Mutex::new(State {
                queue: VecDeque::new(),
                running: false,
            })),
        };

        inst
    }

    pub fn stop(&self) {
        self.player.player().stop();
    }

    pub fn enqueue(&self, track: QueuedTrack) {
        let mut s = self.state.lock().unwrap();

        // We add to the queue and check if the loop is running while holding the state lock

        s.queue.push_back(track.clone());

        if !s.running {
            s.running = true;
            drop(s);
            self.start_loop();
        }

        let _ = self.app.emit("track-queued", track);
    }

    fn start_loop(&self) {
        let state = self.state.clone();
        let player = self.player.clone();
        let app = self.app.clone();

        // This loop will run for as long as there are tracks in the queue; it will exit once it's empty
        tokio::spawn(async move {
            loop {
                let next = {
                    let mut s = state.lock().unwrap();

                    match s.queue.pop_front() {
                        Some(track) => track,
                        None => {
                            s.running = false;
                            break;
                        }
                    }
                };

                let _ = app.emit("track-started", next.clone());

                if let Err(e) = player.play_url(next.url.as_str()).await {
                    error!("play_url failed: {e}");
                    continue;
                }
                player.sleep_until_end().await;
            }
        });
    }

    fn send_updated_state(&self) -> Result<(), impl std::error::Error> {
        self.app.emit("player-state", self.player.state())
    }

    pub fn play(&self) -> Result<(), impl std::error::Error> {
        self.player.player().play();
        self.send_updated_state()
    }

    pub fn pause(&self) -> Result<(), impl std::error::Error> {
        self.player.player().pause();
        self.send_updated_state()
    }

    pub fn set_volume(&self, volume: f32) -> Result<(), impl std::error::Error> {
        self.player.player().set_volume(volume);
        self.send_updated_state()
    }

    pub fn state(&self) -> url_player::State {
        self.player.state()
    }
}
