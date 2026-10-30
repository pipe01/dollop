use std::{
    process,
    sync::{Arc, Mutex},
    time::Instant,
};

use crate::{
    library::Album,
    player::{self, Action, QueuePlayer},
};

use mpris_server::{
    LoopStatus, Metadata, PlaybackRate, PlaybackStatus, Property, RootInterface, Time, TrackId,
    Volume,
    zbus::{self, fdo},
};

struct MprisState {
    status: PlaybackStatus,
    loop_status: LoopStatus,
    position: Time,
    position_updated: Instant,
    metadata: Metadata,
}

pub struct MprisWrapper {
    player: Arc<Mutex<QueuePlayer>>,
    state: Mutex<MprisState>,
}

impl MprisWrapper {
    pub fn new(inner: Arc<Mutex<QueuePlayer>>) -> Self {
        Self {
            player: inner,
            state: Mutex::new(MprisState {
                status: PlaybackStatus::Stopped,
                loop_status: LoopStatus::None,
                position: Time::ZERO,
                position_updated: Instant::now(),
                metadata: Metadata::default(),
            }),
        }
    }

    pub fn update(
        &self,
        new_state: &player::State,
        album: Option<Album>,
        art_url: Option<String>,
    ) -> Vec<Property> {
        let mut state = self.state.lock().unwrap();

        state.status = match (&new_state.current_track, new_state.playing) {
            (None, _) => PlaybackStatus::Stopped,
            (Some(_), false) => PlaybackStatus::Paused,
            (Some(_), true) => PlaybackStatus::Playing,
        };
        state.loop_status = if new_state.is_looping {
            LoopStatus::Playlist
        } else {
            LoopStatus::None
        };

        state.metadata = match &new_state.current_track {
            Some(song) => {
                let path = format!("/track/{}", song.id.1).replace('-', "");

                let mut builder = Metadata::builder()
                    .trackid(TrackId::try_from(path.as_str()).unwrap())
                    .title(song.title.clone())
                    .artist(song.artists.clone())
                    .length(f32_to_time(song.duration));

                if let Some(album) = album {
                    builder = builder.album(album.title);
                }
                if let Some(art_url) = art_url {
                    builder = builder.art_url(art_url);
                }

                builder.build()
            }
            None => Metadata::default(),
        };

        vec![
            Property::PlaybackStatus(state.status),
            Property::LoopStatus(state.loop_status),
            Property::Metadata(state.metadata.clone()),
        ]
    }

    pub fn update_position(&self, pos: f32) {
        let mut state = self.state.lock().unwrap();
        state.position = f32_to_time(pos);
        state.position_updated = Instant::now();
    }
}

impl RootInterface for MprisWrapper {
    async fn raise(&self) -> fdo::Result<()> {
        unreachable!()
    }

    async fn quit(&self) -> fdo::Result<()> {
        process::exit(0);
    }

    async fn can_quit(&self) -> fdo::Result<bool> {
        Ok(true)
    }

    async fn fullscreen(&self) -> fdo::Result<bool> {
        Ok(false)
    }

    async fn set_fullscreen(&self, _fullscreen: bool) -> zbus::Result<()> {
        Ok(())
    }

    async fn can_set_fullscreen(&self) -> fdo::Result<bool> {
        Ok(false)
    }

    async fn can_raise(&self) -> fdo::Result<bool> {
        Ok(true)
    }

    async fn has_track_list(&self) -> fdo::Result<bool> {
        Ok(false)
    }

    async fn identity(&self) -> fdo::Result<String> {
        Ok("Dollop".to_string())
    }

    async fn desktop_entry(&self) -> fdo::Result<String> {
        Ok("Dollop.Application".to_string())
    }

    async fn supported_uri_schemes(&self) -> fdo::Result<Vec<String>> {
        Ok(vec![])
    }

    async fn supported_mime_types(&self) -> fdo::Result<Vec<String>> {
        Ok(vec![])
    }
}

impl mpris_server::PlayerInterface for MprisWrapper {
    async fn next(&self) -> fdo::Result<()> {
        self.player.lock().unwrap().do_action(Action::Next);
        Ok(())
    }

    async fn previous(&self) -> fdo::Result<()> {
        self.player.lock().unwrap().do_action(Action::Previous);
        Ok(())
    }

    async fn pause(&self) -> fdo::Result<()> {
        self.player.lock().unwrap().do_action(Action::Pause);
        Ok(())
    }

    async fn play_pause(&self) -> fdo::Result<()> {
        self.player.lock().unwrap().do_action(Action::PlayPause);
        Ok(())
    }

    async fn stop(&self) -> fdo::Result<()> {
        Ok(())
    }

    async fn play(&self) -> fdo::Result<()> {
        self.player.lock().unwrap().do_action(Action::Play);
        Ok(())
    }

    async fn seek(&self, offset: Time) -> fdo::Result<()> {
        self.player
            .lock()
            .unwrap()
            .do_action(Action::SetPosition(time_to_f32(offset)));
        Ok(())
    }

    async fn set_position(&self, _track_id: TrackId, position: Time) -> fdo::Result<()> {
        self.player
            .lock()
            .unwrap()
            .do_action(Action::SetPosition(time_to_f32(position)));
        Ok(())
    }

    async fn open_uri(&self, _uri: String) -> fdo::Result<()> {
        Ok(())
    }

    async fn playback_status(&self) -> fdo::Result<PlaybackStatus> {
        Ok(self.state.lock().unwrap().status)
    }

    async fn loop_status(&self) -> fdo::Result<LoopStatus> {
        Ok(self.state.lock().unwrap().loop_status)
    }

    async fn set_loop_status(&self, loop_status: LoopStatus) -> zbus::Result<()> {
        self.player
            .lock()
            .unwrap()
            .do_action(Action::SetLoop(matches!(loop_status, LoopStatus::Playlist)));
        Ok(())
    }

    async fn rate(&self) -> fdo::Result<PlaybackRate> {
        Ok(1.0)
    }

    async fn set_rate(&self, _rate: PlaybackRate) -> zbus::Result<()> {
        Ok(())
    }

    async fn shuffle(&self) -> fdo::Result<bool> {
        Ok(false)
    }

    async fn set_shuffle(&self, _shuffle: bool) -> zbus::Result<()> {
        Ok(())
    }

    async fn metadata(&self) -> fdo::Result<Metadata> {
        Ok(self.state.lock().unwrap().metadata.clone())
    }

    async fn volume(&self) -> fdo::Result<Volume> {
        Ok(self.player.lock().unwrap().state.current().volume as Volume)
    }

    async fn set_volume(&self, volume: Volume) -> zbus::Result<()> {
        self.player
            .lock()
            .unwrap()
            .do_action(Action::SetVolume(volume as f32));
        Ok(())
    }

    async fn position(&self) -> fdo::Result<Time> {
        let state = self.state.lock().unwrap();
        let since_update = Instant::now().duration_since(state.position_updated);

        Ok(state.position + Time::from_micros(since_update.as_micros() as i64))
    }

    async fn minimum_rate(&self) -> fdo::Result<PlaybackRate> {
        Ok(1.0)
    }

    async fn maximum_rate(&self) -> fdo::Result<PlaybackRate> {
        Ok(1.0)
    }

    async fn can_go_next(&self) -> fdo::Result<bool> {
        Ok(true)
    }

    async fn can_go_previous(&self) -> fdo::Result<bool> {
        Ok(true)
    }

    async fn can_play(&self) -> fdo::Result<bool> {
        Ok(true)
    }

    async fn can_pause(&self) -> fdo::Result<bool> {
        Ok(true)
    }

    async fn can_seek(&self) -> fdo::Result<bool> {
        Ok(true)
    }

    async fn can_control(&self) -> fdo::Result<bool> {
        Ok(true)
    }
}

pub fn f32_to_time(t: f32) -> Time {
    Time::from_micros((t * 1_000_000.0) as i64)
}

pub fn time_to_f32(t: Time) -> f32 {
    (t.as_micros() as f32) / 1_000_000.0
}
