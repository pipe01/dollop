use serde::Serialize;

use crate::{discovery::queue::ItemStatus, player};

#[derive(Clone, Serialize, Debug)]
pub enum Event {
    PlayerStateUpdate(player::State),
    PlayerPositionUpdate(f32),

    DownloadQueuedItem { id: String, prompt: String },
    DownloadItemUpdate(String, ItemStatus),
}

pub type EventChannel = tokio::sync::broadcast::Sender<Event>;
