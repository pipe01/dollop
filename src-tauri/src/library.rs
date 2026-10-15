use std::{collections::BTreeMap, sync::Arc};

use jellyfin_api::{ApiError, ApiOpError, BaseItemDto, BaseItemKind, ItemFields};
use ordered_hash_map::OrderedHashMap;
use serde::Serialize;
use thiserror::Error;
use tracing::debug;

use crate::jellyfin::Jellyfin;

#[derive(Error, Debug)]
pub enum LibraryError {
    #[error("HTTP error: {0}")]
    TransportError(String),
    #[error("API error response status {status}: {body}")]
    ApiError { status: u16, body: String },
}

impl<T> From<ApiError<T>> for LibraryError {
    fn from(value: ApiError<T>) -> Self {
        Self::ApiError {
            status: value.status,
            body: value.body,
        }
    }
}

impl<T: std::fmt::Debug> From<ApiOpError<T>> for LibraryError {
    fn from(value: ApiOpError<T>) -> Self {
        match value {
            ApiOpError::Transport(http_error) => Self::TransportError(http_error.to_string()),
            ApiOpError::Api(api_error) => api_error.into(),
        }
    }
}

#[derive(Serialize, Clone)]
pub struct Album {
    pub id: String,
    pub title: String,
    pub artists: Vec<String>,
    pub image_tag: Option<String>,
    pub year: Option<i32>,
    pub total_seconds: f32,
    pub song_count: u32,
}

impl From<&Box<BaseItemDto>> for Album {
    fn from(value: &Box<BaseItemDto>) -> Self {
        Self {
            id: value.id.unwrap().to_string(),
            title: value.name.clone().flatten().unwrap_or_default(),
            artists: value.artists.clone().flatten().unwrap_or_else(|| vec![]),
            image_tag: value.image_tags.clone().flatten().and_then(|v| {
                v.additional_properties
                    .get("Primary")
                    .and_then(|v| v.clone())
            }),
            year: value.production_year.flatten(),
            total_seconds: value
                .run_time_ticks
                .flatten()
                .map(|t| (t as f32) / 10_000_000.0)
                .unwrap_or(0.0),
            song_count: value.child_count.flatten().unwrap_or(0) as u32,
        }
    }
}

#[derive(Serialize, Clone)]
pub struct Song {
    pub id: String,
    pub title: String,
    pub artists: Vec<String>,
    pub album_id: String,
    pub duration: f32,
}

impl From<&Box<BaseItemDto>> for Song {
    fn from(value: &Box<BaseItemDto>) -> Self {
        Self {
            id: value.id.unwrap().to_string(),
            title: value.name.clone().flatten().unwrap_or_default(),
            artists: value.artists.clone().flatten().unwrap_or_else(|| vec![]),
            album_id: value.album_id.flatten().map(|i| i.to_string()).unwrap(),
            duration: value
                .run_time_ticks
                .flatten()
                .map(|t| (t as f32) / 10_000_000.0)
                .unwrap_or(0.0),
        }
    }
}

pub struct Library {
    jellyfin: Arc<Jellyfin>,

    albums: Option<OrderedHashMap<String, Album>>,
    album_songs: BTreeMap<String, Vec<Song>>,
    songs: BTreeMap<String, Song>,
}

impl Library {
    pub fn new(jellyfin: Arc<Jellyfin>) -> Self {
        Self {
            jellyfin,
            albums: None,
            album_songs: BTreeMap::new(),
            songs: BTreeMap::new(),
        }
    }

    pub fn clear(&mut self) {
        self.albums = None;
        self.album_songs.clear();
        self.songs.clear();

        debug!("Cleared library cache");
    }

    async fn ensure_albums(&mut self) -> Result<(), LibraryError> {
        if self.albums.is_none() {
            debug!("Fetching albums list");

            let user_id = self.jellyfin.user().unwrap().id.unwrap().to_string();

            let resp = self
                .jellyfin
                .client()
                .get_items(
                    Some(user_id),
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Option::<String>::None,
                    Option::<String>::None,
                    Option::<String>::None,
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Option::<String>::None,
                    None,
                    Option::<String>::None,
                    Some(vec![ItemFields::ChildCount]),
                    None,
                    Some(vec![BaseItemKind::MusicAlbum]),
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Option::<String>::None,
                    Option::<String>::None,
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                )
                .await?
                .items
                .unwrap_or_else(|| vec![]);

            let albums_iter = resp.iter().map(|i| {
                let album: Album = i.into();

                (album.id.clone(), album)
            });

            self.albums = Some(OrderedHashMap::from_iter(albums_iter));
        }

        Ok(())
    }

    pub async fn get_album(&mut self, id: String) -> Result<Option<Album>, LibraryError> {
        self.ensure_albums().await?;

        Ok(self.albums.as_ref().unwrap().get(&id).cloned())
    }

    pub async fn get_albums(&mut self) -> Result<Vec<&Album>, LibraryError> {
        self.ensure_albums().await?;

        Ok(self.albums.as_ref().unwrap().values().collect())
    }

    pub async fn get_album_songs(&mut self, album_id: String) -> Result<&Vec<Song>, LibraryError> {
        if !self.album_songs.contains_key(&album_id) {
            let user_id = self.jellyfin.user().unwrap().id.unwrap().to_string();

            debug!(album_id, "Fetching songs list for album");

            let resp = self
                .jellyfin
                .client()
                .get_items(
                    Some(user_id),
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Option::<String>::None,
                    Option::<String>::None,
                    Option::<String>::None,
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Option::<String>::None,
                    None,
                    Option::<String>::None,
                    Some(vec![ItemFields::ChildCount]),
                    None,
                    Some(vec![BaseItemKind::Audio]),
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Some(vec![album_id.clone()]),
                    None,
                    None,
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    Option::<String>::None,
                    Option::<String>::None,
                    Option::<String>::None,
                    None,
                    None,
                    None,
                    None,
                    None,
                    None,
                )
                .await?;

            let songs = resp.items.as_ref().unwrap().iter().map(Into::into);

            self.songs
                .extend(songs.clone().map(|s: Song| (s.id.clone(), s)));

            self.album_songs.insert(album_id.clone(), songs.collect());
        }

        Ok(&self.album_songs[&album_id])
    }

    pub fn get_song(&self, song_id: &String) -> Option<&Song> {
        self.songs.get(song_id)
    }
}
