use std::{
    collections::{BTreeMap, HashMap},
    sync::Arc,
};

use jellyfin_api::{ApiError, ApiOpError, BaseItemDto, BaseItemKind, ItemFields};
use ordered_hash_map::OrderedHashMap;
use serde::Serialize;
use thiserror::Error;
use tokio::sync::Mutex;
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

pub trait SongContainer {
    fn id(&self) -> String;
    fn container_type() -> &'static str;
}

trait JellyfinItem {
    fn kind() -> BaseItemKind;
    fn id(&self) -> String;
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

impl From<Box<BaseItemDto>> for Album {
    fn from(value: Box<BaseItemDto>) -> Self {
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

impl JellyfinItem for Album {
    fn kind() -> BaseItemKind {
        BaseItemKind::MusicAlbum
    }

    fn id(&self) -> String {
        self.id.clone()
    }
}

impl SongContainer for Album {
    fn container_type() -> &'static str {
        BaseItemKind::MusicAlbum.as_str()
    }

    fn id(&self) -> String {
        self.id.clone()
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

impl JellyfinItem for Song {
    fn kind() -> BaseItemKind {
        BaseItemKind::Audio
    }

    fn id(&self) -> String {
        self.id.clone()
    }
}

impl From<Box<BaseItemDto>> for Song {
    fn from(value: Box<BaseItemDto>) -> Self {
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

#[derive(Serialize, Clone)]
pub struct Playlist {
    pub id: String,
    pub title: String,
}

impl JellyfinItem for Playlist {
    fn kind() -> BaseItemKind {
        BaseItemKind::Playlist
    }

    fn id(&self) -> String {
        self.id.clone()
    }
}

impl From<Box<BaseItemDto>> for Playlist {
    fn from(value: Box<BaseItemDto>) -> Self {
        Self {
            id: value.id.unwrap().to_string(),
            title: value.name.clone().flatten().unwrap_or_default(),
        }
    }
}

struct CachedItemMap<T: JellyfinItem + From<Box<BaseItemDto>>> {
    jellyfin: Arc<Jellyfin>,
    map: Option<OrderedHashMap<String, T>>,
    lock: Arc<Mutex<()>>,
}

impl<T: JellyfinItem + From<Box<BaseItemDto>>> CachedItemMap<T> {
    fn new(jellyfin: Arc<Jellyfin>) -> Self {
        Self {
            jellyfin,
            map: None,
            lock: Arc::new(Mutex::new(())),
        }
    }

    fn clear(&mut self) {
        self.map = None;
    }

    async fn get(&mut self) -> Result<&OrderedHashMap<String, T>, LibraryError> {
        let _unused = self.lock.lock().await;

        if self.map.is_none() {
            debug!(kind = T::kind().as_str(), "Fetching jellyfin items list");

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

            let items_iter = resp.into_iter().map(|i| {
                let item: T = i.into();

                (item.id().clone(), item)
            });

            self.map = Some(OrderedHashMap::from_iter(items_iter));
        }

        Ok(&self.map.as_ref().unwrap())
    }
}

pub struct Library {
    jellyfin: Arc<Jellyfin>,

    albums: CachedItemMap<Album>,
    playlists: CachedItemMap<Playlist>,

    container_songs: HashMap<(&'static str, String), Vec<Song>>,
    songs: BTreeMap<String, Song>,
}

impl Library {
    pub fn new(jellyfin: Arc<Jellyfin>) -> Self {
        Self {
            jellyfin: jellyfin.clone(),
            albums: CachedItemMap::new(jellyfin.clone()),
            playlists: CachedItemMap::new(jellyfin.clone()),
            container_songs: HashMap::new(),
            songs: BTreeMap::new(),
        }
    }

    pub fn clear(&mut self) {
        self.albums.clear();
        self.container_songs.clear();
        self.songs.clear();

        debug!("Cleared library cache");
    }

    pub async fn get_album(&mut self, id: String) -> Result<Option<&Album>, LibraryError> {
        let albums = self.albums.get().await?;

        Ok(albums.get(&id))
    }

    pub async fn get_albums(&mut self) -> Result<Vec<&Album>, LibraryError> {
        let albums = self.albums.get().await?;

        Ok(albums.values().collect())
    }

    pub async fn get_playlist(&mut self, id: String) -> Result<Option<&Playlist>, LibraryError> {
        let playlists = self.playlists.get().await?;

        Ok(playlists.get(&id))
    }

    pub async fn get_playlists(&mut self) -> Result<Vec<&Playlist>, LibraryError> {
        let playlists = self.playlists.get().await?;

        Ok(playlists.values().collect())
    }

    pub async fn get_container_songs<T: SongContainer>(
        &mut self,
        container: &T,
    ) -> Result<&Vec<Song>, LibraryError> {
        let key = (T::container_type(), container.id());

        if !self.container_songs.contains_key(&key) {
            let user_id = self.jellyfin.user().unwrap().id.unwrap().to_string();

            debug!(
                cont_type = T::container_type(),
                id = container.id(),
                "Fetching songs list for container"
            );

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
                    Some(container.id()),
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
                .await?;

            let songs = resp.items.unwrap().into_iter().map(Into::into);

            self.songs
                .extend(songs.clone().map(|s: Song| (s.id.clone(), s)));

            self.container_songs.insert(key.clone(), songs.collect());
        }

        Ok(&self.container_songs[&key])
    }

    pub fn get_song(&self, song_id: &String) -> Option<&Song> {
        self.songs.get(song_id)
    }
}
