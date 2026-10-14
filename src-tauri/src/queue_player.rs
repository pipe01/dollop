use std::{
    collections::VecDeque,
    sync::{Arc, Mutex},
    time::Duration,
};

use serde::Serialize;
use tracing::error;

use crate::url_player::UrlPlayer;

#[derive(Serialize)]
pub struct QueuedTrack {
    pub id: String,
    pub url: String,
    pub duration: Duration,
}

struct State {
    queue: VecDeque<QueuedTrack>,
    running: bool,
}

pub struct QueuePlayer {
    player: Arc<UrlPlayer>,
    state: Arc<Mutex<State>>,
}

impl QueuePlayer {
    pub fn new(http_client: reqwest::Client) -> Self {
        let inst = Self {
            player: Arc::new(UrlPlayer::new(http_client.clone())),
            state: Arc::new(Mutex::new(State {
                queue: VecDeque::new(),
                running: false,
            })),
        };

        inst
    }

    pub async fn enqueue(&self, track: QueuedTrack) {
        let mut s = self.state.lock().unwrap();

        // We add to the queue and check if the loop is running while holding the state lock

        s.queue.push_back(track);

        if !s.running {
            s.running = true;
            drop(s);
            self.start_loop();
        }
    }

    fn start_loop(&self) {
        let state = self.state.clone();
        let player = self.player.clone();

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

                if let Err(e) = player.play_url(next.url.as_str()).await {
                    error!("play_url failed: {e}");
                    continue;
                }
                player.sleep_until_end().await;
            }
        });
    }

    pub fn player(&self) -> Arc<UrlPlayer> {
        self.player.clone()
    }
}
