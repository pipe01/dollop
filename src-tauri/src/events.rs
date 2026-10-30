use serde::Serialize;

use crate::player;

#[derive(Clone, Serialize)]
pub enum Event {
    PlayerStateUpdate(player::State),
    PlayerPositionUpdate(f32),
}
