use std::{collections::HashMap, fmt::Display, sync::Arc};

use jellyfin_api::{ApiError, ApiOpError, BaseItemDto, BaseItemKind, ItemFields};
use serde::{Deserialize, Serialize};
use thiserror::Error;
use tracing::debug;

use crate::jellyfin::Jellyfin;

#[derive(Error, Debug)]
pub enum LibraryError {
    #[error("HTTP error: {0}")]
    TransportError(String),
    #[error("API error response status {status}: {body}")]
    ApiError { status: u16, body: String },
    #[error("Not found")]
    NotFound,
}

impl<T> From<ApiError<T>> for LibraryError {
    fn from(value: ApiError<T>) -> Self {
        match value.status {
            404 => Self::NotFound,
            _ => Self::ApiError {
                status: value.status,
                body: value.body,
            },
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

#[derive(Debug, Hash, PartialEq, Eq, Serialize, Deserialize, Clone, Copy)]
pub enum ItemKind {
    Song,
    Album,
    Playlist,
}

impl ItemKind {
    fn contains(self, child: ItemKind) -> bool {
        match (self, child) {
            (Self::Album, Self::Song) => true,
            (Self::Playlist, Self::Song) => true,
            _ => false,
        }
    }
}

impl Display for ItemKind {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        match *self {
            Self::Song => write!(f, "Song"),
            Self::Album => write!(f, "Album"),
            Self::Playlist => write!(f, "Playlist"),
        }
    }
}

#[derive(Debug, Hash, PartialEq, Eq, Serialize, Deserialize, Clone)]
pub struct GlobalItemId(pub ItemKind, pub String);

impl Display for GlobalItemId {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        (&self.0).fmt(f)?;
        f.write_str("://")?;
        f.write_str(self.1.as_str())?;

        Ok(())
    }
}

pub trait JellyfinItem: From<Box<BaseItemDto>> {
    fn extra_fields() -> Vec<ItemFields>;

    fn id(&self) -> &GlobalItemId;
}

#[derive(Serialize, Clone)]
pub struct Album {
    pub id: GlobalItemId,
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
            id: GlobalItemId(ItemKind::Album, value.id.unwrap().to_string()),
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
    fn extra_fields() -> Vec<ItemFields> {
        vec![ItemFields::ChildCount]
    }

    fn id(&self) -> &GlobalItemId {
        &self.id
    }
}

#[derive(Serialize, Clone, Debug)]
pub struct Song {
    pub id: GlobalItemId,
    pub title: String,
    pub artists: Vec<String>,
    pub album_id: GlobalItemId,
    pub duration: f32,
}

impl JellyfinItem for Song {
    fn extra_fields() -> Vec<ItemFields> {
        vec![]
    }

    fn id(&self) -> &GlobalItemId {
        &self.id
    }
}

impl PartialEq for Song {
    fn eq(&self, other: &Self) -> bool {
        self.id == other.id
    }
}

impl Eq for Song {}

impl From<Box<BaseItemDto>> for Song {
    fn from(value: Box<BaseItemDto>) -> Self {
        Self {
            id: GlobalItemId(ItemKind::Song, value.id.unwrap().to_string()),
            title: value.name.clone().flatten().unwrap_or_default(),
            artists: value.artists.clone().flatten().unwrap_or_else(|| vec![]),
            album_id: GlobalItemId(
                ItemKind::Album,
                value.album_id.flatten().map(|i| i.to_string()).unwrap(),
            ),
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
    pub id: GlobalItemId,
    pub title: String,
    pub image_tag: Option<String>,
    pub total_seconds: f32,
    pub song_count: u32,
}

impl JellyfinItem for Playlist {
    fn extra_fields() -> Vec<ItemFields> {
        vec![ItemFields::ChildCount]
    }

    fn id(&self) -> &GlobalItemId {
        &self.id
    }
}

impl From<Box<BaseItemDto>> for Playlist {
    fn from(value: Box<BaseItemDto>) -> Self {
        Self {
            id: GlobalItemId(ItemKind::Playlist, value.id.unwrap().to_string()),
            title: value.name.clone().flatten().unwrap_or_default(),
            image_tag: value.image_tags.clone().flatten().and_then(|v| {
                v.additional_properties
                    .get("Primary")
                    .and_then(|v| v.clone())
            }),
            total_seconds: value
                .run_time_ticks
                .flatten()
                .map(|t| (t as f32) / 10_000_000.0)
                .unwrap_or(0.0),
            song_count: value.child_count.flatten().unwrap_or(0) as u32,
        }
    }
}

pub struct Library {
    jellyfin: Arc<Jellyfin>,

    pub albums_list: CachedItemsQuery<Album>,
    pub playlists_list: CachedItemsQuery<Playlist>,

    pub all_albums: ItemsMap<Album>,
    pub all_playlists: ItemsMap<Playlist>,
    pub all_songs: ItemsMap<Song>,

    container_songs: HashMap<GlobalItemId, Vec<Song>>,
}

impl Library {
    pub fn new(jellyfin: Arc<Jellyfin>) -> Self {
        Self {
            jellyfin: jellyfin.clone(),
            albums_list: CachedItemsQuery::new(
                GetItemsQuery {
                    include_item_types: Some(vec![BaseItemKind::MusicAlbum]),
                    fields: Some(Album::extra_fields()),
                    ..Default::default()
                },
                jellyfin.clone(),
            ),
            playlists_list: CachedItemsQuery::new(
                GetItemsQuery {
                    include_item_types: Some(vec![BaseItemKind::Playlist]),
                    fields: Some(Album::extra_fields()),
                    ..Default::default()
                },
                jellyfin.clone(),
            ),
            all_albums: ItemsMap::new(jellyfin.clone()),
            all_playlists: ItemsMap::new(jellyfin.clone()),
            all_songs: ItemsMap::new(jellyfin.clone()),
            container_songs: HashMap::new(),
        }
    }

    pub fn clear(&mut self) {
        self.albums_list.clear();
        self.playlists_list.clear();
        self.all_albums.clear();
        self.all_playlists.clear();
        self.all_songs.clear();
        self.container_songs.clear();

        debug!("Cleared library cache");
    }

    pub async fn get_container_songs(
        &mut self,
        container_id: &GlobalItemId,
    ) -> Result<&Vec<Song>, LibraryError> {
        assert!(container_id.0.contains(ItemKind::Song));

        if !self.container_songs.contains_key(&container_id) {
            let user_id = self.jellyfin.user().unwrap().id.unwrap().to_string();

            debug!(id = %container_id, "Fetching songs list for container");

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
                    Some(container_id.1.clone()),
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

            songs.clone().for_each(|s| self.all_songs.store(s));

            self.container_songs
                .insert(container_id.clone(), songs.collect());
        }

        Ok(&self.container_songs[&container_id])
    }

    pub async fn add_songs_to_playlist(
        &mut self,
        song_ids: Vec<String>,
        playlist_id: GlobalItemId,
    ) -> Result<(), LibraryError> {
        self.all_playlists.remove(&playlist_id.1);
        self.container_songs.remove(&playlist_id);

        self.jellyfin
            .client()
            .add_item_to_playlist(playlist_id.1, Some(song_ids), None, self.jellyfin.user_id())
            .await?;

        Ok(())
    }
}

pub struct CachedItemsQuery<T: JellyfinItem> {
    client: Arc<Jellyfin>,

    query: GetItemsQuery,
    items: Vec<T>,
    item_map: HashMap<GlobalItemId, usize>,
    total_count: Option<usize>,
    reached_end: bool,
}

impl<T: JellyfinItem> CachedItemsQuery<T> {
    fn new(query: GetItemsQuery, client: Arc<Jellyfin>) -> Self {
        Self {
            client,
            query,
            items: vec![],
            item_map: HashMap::new(),
            total_count: None,
            reached_end: false,
        }
    }

    pub fn clear(&mut self) {
        debug!(type = Self::type_name(), "Cleared cached items");

        self.items.clear();
        self.item_map.clear();
        self.total_count = None;
        self.reached_end = false;
    }

    fn type_name() -> &'static str {
        std::any::type_name::<T>()
    }

    pub fn total_count(&self) -> Option<usize> {
        self.total_count
    }

    pub async fn get_items(
        &mut self,
        start_index: usize,
        limit: usize,
    ) -> Result<&[T], LibraryError> {
        while !self.reached_end && self.items.len() < start_index + limit {
            let user_id = self.client.user_id().unwrap();
            let fetch_start_index = self.items.len() as i32;

            let resp = self
                .query
                .perform(
                    self.client.client(),
                    user_id,
                    fetch_start_index,
                    limit as i32,
                )
                .await?;

            assert_eq!(fetch_start_index, resp.start_index.unwrap());

            let resp_item_count = resp.items.as_ref().unwrap().len();

            self.reached_end = resp_item_count < limit;
            self.total_count = resp.total_record_count.map(|v| v as usize);

            debug!(
                start = start_index,
                count = resp_item_count,
                server_total = self.total_count,
                type = Self::type_name(),
                "Fetched items"
            );

            self.item_map.reserve(resp_item_count);
            self.items.reserve(resp_item_count);

            for item in resp.items.unwrap().into_iter().map(Into::<T>::into) {
                self.item_map.insert(item.id().clone(), self.items.len());
                self.items.push(item);
            }
        }

        Ok(&self.items.as_slice()[start_index..(start_index + limit).min(self.items.len())])
    }

    pub fn lookup(&self, id: &GlobalItemId) -> Option<&T> {
        self.item_map.get(id).map(|idx| &self.items[*idx])
    }
}

pub struct ItemsMap<T: JellyfinItem> {
    client: Arc<Jellyfin>,
    map: HashMap<String, T>,
}

impl<T: JellyfinItem> ItemsMap<T> {
    fn new(client: Arc<Jellyfin>) -> Self {
        Self {
            client,
            map: HashMap::new(),
        }
    }

    fn clear(&mut self) {
        self.map.clear();
    }

    fn remove(&mut self, id: &String) {
        self.map.remove(id);
    }

    pub async fn get(&mut self, id: &String) -> Result<Option<&T>, LibraryError> {
        let user_id = self.client.user_id().unwrap();

        if !self.map.contains_key(id) {
            let resp = self
                .client
                .client()
                .get_item(id, Some(user_id))
                .await
                .map_err(|e| Into::<LibraryError>::into(e));

            match resp {
                Err(LibraryError::NotFound) => return Ok(None),
                Err(err) => return Err(err),
                Ok(base_item) => {
                    let item = Box::new(base_item).into();

                    self.map.insert(id.clone(), item);
                }
            };
        }

        Ok(Some(&self.map[id]))
    }

    fn store(&mut self, item: T) {
        self.map.insert(item.id().1.clone(), item);
    }
}

#[derive(Clone, Default)]
struct GetItemsQuery {
    max_official_rating: Option<String>,
    has_theme_song: Option<bool>,
    has_theme_video: Option<bool>,
    has_subtitles: Option<bool>,
    has_special_feature: Option<bool>,
    has_trailer: Option<bool>,
    adjacent_to: Option<String>,
    index_number: Option<i32>,
    parent_index_number: Option<i32>,
    has_parental_rating: Option<bool>,
    is_hd: Option<bool>,
    is4_k: Option<bool>,
    location_types: Option<Vec<jellyfin_api::LocationType>>,
    exclude_location_types: Option<Vec<jellyfin_api::LocationType>>,
    is_missing: Option<bool>,
    is_unaired: Option<bool>,
    // min_community_rating: Option<f64>,
    // min_critic_rating: Option<f64>,
    min_premiere_date: Option<String>,
    min_date_last_saved: Option<String>,
    min_date_last_saved_for_user: Option<String>,
    max_premiere_date: Option<String>,
    has_overview: Option<bool>,
    has_imdb_id: Option<bool>,
    has_tmdb_id: Option<bool>,
    has_tvdb_id: Option<bool>,
    is_movie: Option<bool>,
    is_series: Option<bool>,
    is_news: Option<bool>,
    is_kids: Option<bool>,
    is_sports: Option<bool>,
    exclude_item_ids: Option<Vec<String>>,
    recursive: Option<bool>,
    search_term: Option<String>,
    sort_order: Option<Vec<jellyfin_api::SortOrder>>,
    parent_id: Option<String>,
    fields: Option<Vec<ItemFields>>,
    exclude_item_types: Option<Vec<BaseItemKind>>,
    include_item_types: Option<Vec<BaseItemKind>>,
    filters: Option<Vec<jellyfin_api::ItemFilter>>,
    is_favorite: Option<bool>,
    media_types: Option<Vec<jellyfin_api::MediaType>>,
    image_types: Option<Vec<jellyfin_api::ImageType>>,
    sort_by: Option<Vec<jellyfin_api::ItemSortBy>>,
    is_played: Option<bool>,
    genres: Option<Vec<String>>,
    official_ratings: Option<Vec<String>>,
    tags: Option<Vec<String>>,
    years: Option<Vec<i32>>,
    enable_user_data: Option<bool>,
    image_type_limit: Option<i32>,
    enable_image_types: Option<Vec<jellyfin_api::ImageType>>,
    person: Option<String>,
    person_ids: Option<Vec<String>>,
    person_types: Option<Vec<String>>,
    studios: Option<Vec<String>>,
    artists: Option<Vec<String>>,
    exclude_artist_ids: Option<Vec<String>>,
    artist_ids: Option<Vec<String>>,
    album_artist_ids: Option<Vec<String>>,
    contributing_artist_ids: Option<Vec<String>>,
    albums: Option<Vec<String>>,
    album_ids: Option<Vec<String>>,
    ids: Option<Vec<String>>,
    video_types: Option<Vec<jellyfin_api::VideoType>>,
    min_official_rating: Option<String>,
    is_locked: Option<bool>,
    is_place_holder: Option<bool>,
    has_official_rating: Option<bool>,
    collapse_box_set_items: Option<bool>,
    min_width: Option<i32>,
    min_height: Option<i32>,
    max_width: Option<i32>,
    max_height: Option<i32>,
    is3_d: Option<bool>,
    series_status: Option<Vec<jellyfin_api::SeriesStatus>>,
    name_starts_with_or_greater: Option<String>,
    name_starts_with: Option<String>,
    name_less_than: Option<String>,
    studio_ids: Option<Vec<String>>,
    genre_ids: Option<Vec<String>>,
    audio_languages: Option<Vec<String>>,
    subtitle_languages: Option<Vec<String>>,
    enable_total_record_count: Option<bool>,
    enable_images: Option<bool>,
}

impl GetItemsQuery {
    async fn perform(
        &self,
        client: &jellyfin_api::HttpClient,
        user_id: String,
        start_index: i32,
        limit: i32,
    ) -> Result<jellyfin_api::BaseItemDtoQueryResult, ApiOpError<serde_json::Value>> {
        client
            .get_items(
                Some(user_id),
                self.max_official_rating.clone(),
                self.has_theme_song,
                self.has_theme_video,
                self.has_subtitles,
                self.has_special_feature,
                self.has_trailer,
                self.adjacent_to.clone(),
                self.index_number,
                self.parent_index_number,
                self.has_parental_rating,
                self.is_hd,
                self.is4_k,
                self.location_types.clone(),
                self.exclude_location_types.clone(),
                self.is_missing,
                self.is_unaired,
                None,
                None,
                self.min_premiere_date.clone(),
                self.min_date_last_saved.clone(),
                self.min_date_last_saved_for_user.clone(),
                self.max_premiere_date.clone(),
                self.has_overview,
                self.has_imdb_id,
                self.has_tmdb_id,
                self.has_tvdb_id,
                self.is_movie,
                self.is_series,
                self.is_news,
                self.is_kids,
                self.is_sports,
                self.exclude_item_ids.clone(),
                Some(start_index),
                Some(limit),
                self.recursive,
                self.search_term.clone(),
                self.sort_order.clone(),
                self.parent_id.clone(),
                self.fields.clone(),
                self.exclude_item_types.clone(),
                self.include_item_types.clone(),
                self.filters.clone(),
                self.is_favorite,
                self.media_types.clone(),
                self.image_types.clone(),
                self.sort_by.clone(),
                self.is_played,
                self.genres.clone(),
                self.official_ratings.clone(),
                self.tags.clone(),
                self.years.clone(),
                self.enable_user_data,
                self.image_type_limit,
                self.enable_image_types.clone(),
                self.person.clone(),
                self.person_ids.clone(),
                self.person_types.clone(),
                self.studios.clone(),
                self.artists.clone(),
                self.exclude_artist_ids.clone(),
                self.artist_ids.clone(),
                self.album_artist_ids.clone(),
                self.contributing_artist_ids.clone(),
                self.albums.clone(),
                self.album_ids.clone(),
                self.ids.clone(),
                self.video_types.clone(),
                self.min_official_rating.clone(),
                self.is_locked,
                self.is_place_holder,
                self.has_official_rating,
                self.collapse_box_set_items,
                self.min_width,
                self.min_height,
                self.max_width,
                self.max_height,
                self.is3_d,
                self.series_status.clone(),
                self.name_starts_with_or_greater.clone(),
                self.name_starts_with.clone(),
                self.name_less_than.clone(),
                self.studio_ids.clone(),
                self.genre_ids.clone(),
                self.audio_languages.clone(),
                self.subtitle_languages.clone(),
                self.enable_total_record_count,
                self.enable_images,
            )
            .await
    }
}
