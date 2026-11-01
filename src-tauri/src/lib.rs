mod app_state;
mod cached_storage;
mod discovery;
mod events;
mod jellyfin;
mod library;
mod mpris_player;
mod player;
mod settings;

use std::{sync::Arc, time::Duration};

use clap::Parser;
use tauri::{Manager, RunEvent, State};
use tokio::{
    sync::{RwLock, broadcast},
    time::timeout,
};
use tracing::{error, info};

use crate::{
    app_state::{AppError, AppState},
    events::Event,
    library::{Album, GlobalItemId, Playlist, PlaylistAction, Song},
    player::Action,
};

#[tauri::command]
/// Used exclusively for the TypeScript generator to generate the Event type
fn dummy() -> Event {
    unreachable!()
}

#[tauri::command]
async fn check_saved_auth(state: State<'_, RwLock<AppState>>) -> Result<Option<String>, AppError> {
    let mut state = state.write().await;

    if !state.jellyfin().is_some() {
        info!("Checking stored auth");

        let result = timeout(Duration::from_secs(5), state.check_saved_auth()).await;

        match result {
            Ok(Ok(true)) => info!("Stored auth is valid"),
            Ok(Ok(false)) => info!("No stored auth"),
            Ok(Err(err)) => {
                error!(?err, "Failed to check stored auth");
                return Err(err);
            }
            Err(_) => {
                error!("Timed out while testing saved auth");
                return Err(AppError::Timeout);
            }
        }
    }

    Ok(state.jellyfin().map(|j| j.base_url().clone()))
}

#[tauri::command]
async fn log_in(
    state: State<'_, RwLock<AppState>>,
    base_url: String,
    username: String,
    password: String,
) -> Result<(), AppError> {
    let mut state = state.write().await;

    if state.jellyfin().is_some() {
        return Ok(());
    }

    state.log_in(base_url, username, password).await?;

    Ok(())
}

#[tauri::command]
async fn log_out(state: State<'_, RwLock<AppState>>) -> Result<(), ()> {
    state.write().await.log_out();

    Ok(())
}

#[tauri::command]
async fn library_clear_cache(state: State<'_, RwLock<AppState>>) -> Result<(), ()> {
    state
        .read()
        .await
        .library()
        .unwrap()
        .write()
        .await
        .clear()
        .await;

    Ok(())
}

#[tauri::command]
async fn library_get_album(
    state: State<'_, RwLock<AppState>>,
    id: GlobalItemId,
) -> Result<Option<Arc<Album>>, AppError> {
    let state = state.read().await;

    Ok(state
        .library()
        .unwrap()
        .read()
        .await
        .all_albums
        .get(&id.1)
        .await?)
}

#[tauri::command]
async fn library_get_albums(
    state: State<'_, RwLock<AppState>>,
    start_index: usize,
    limit: usize,
) -> Result<(Vec<Album>, usize), AppError> {
    let state = state.read().await;

    let library = state.library().unwrap().read().await;
    let mut albums_list = library.albums_list.write().await;

    let items = albums_list
        .get_items(start_index, limit)
        .await?
        .into_iter()
        .cloned()
        .collect();

    let total = albums_list.total_count().unwrap_or(0);

    Ok((items, total))
}

#[tauri::command]
async fn library_get_playlist(
    state: State<'_, RwLock<AppState>>,
    id: GlobalItemId,
) -> Result<Option<Arc<Playlist>>, AppError> {
    let state = state.read().await;

    Ok(state
        .library()
        .unwrap()
        .read()
        .await
        .all_playlists
        .get(&id.1)
        .await?)
}

#[tauri::command]
async fn library_get_playlists(
    state: State<'_, RwLock<AppState>>,
    start_index: usize,
    limit: usize,
) -> Result<(Vec<Playlist>, usize), AppError> {
    let state = state.read().await;

    let library = state.library().unwrap().read().await;
    let mut playlists_list = library.playlists_list.write().await;

    let items = playlists_list
        .get_items(start_index, limit)
        .await?
        .into_iter()
        .cloned()
        .collect();

    let total = playlists_list.total_count().unwrap_or(0);

    Ok((items, total))
}

#[tauri::command]
async fn library_get_songs(
    state: State<'_, RwLock<AppState>>,
    album_id: GlobalItemId,
) -> Result<Arc<Vec<Song>>, AppError> {
    let state = state.read().await;

    let library = state.library().unwrap().read().await;

    Ok(library.get_container_songs(&album_id).await?.clone())
}

#[tauri::command]
async fn library_do_playlist_action(
    state: State<'_, RwLock<AppState>>,
    playlist_id: GlobalItemId,
    action: PlaylistAction,
) -> Result<(), AppError> {
    let state = state.read().await;

    let mut library = state.library().unwrap().write().await;

    library.do_playlist_action(playlist_id, action).await?;

    Ok(())
}

#[tauri::command]
async fn library_set_item_image(
    state: State<'_, RwLock<AppState>>,
    id: GlobalItemId,
    image_type: String,
    image_path: String,
) -> Result<(), AppError> {
    let data = std::fs::read(image_path)?;

    let state = state.read().await;

    state
        .library()
        .unwrap()
        .write()
        .await
        .set_item_image(id, image_type, data)
        .await?;

    Ok(())
}

#[tauri::command]
async fn library_edit_playlist(
    state: State<'_, RwLock<AppState>>,
    id: GlobalItemId,
    title: Option<String>,
    overview: Option<String>,
) -> Result<(), AppError> {
    state
        .read()
        .await
        .library()
        .unwrap()
        .write()
        .await
        .edit_playlist(id, title, overview)
        .await?;

    Ok(())
}

#[tauri::command]
async fn library_create_playlist(
    state: State<'_, RwLock<AppState>>,
    title: String,
    item_ids: Vec<GlobalItemId>,
) -> Result<Arc<Playlist>, AppError> {
    let playlist = state
        .read()
        .await
        .library()
        .unwrap()
        .write()
        .await
        .create_playlist(title, item_ids)
        .await?;

    Ok(playlist)
}

#[tauri::command]
async fn library_delete_items(
    state: State<'_, RwLock<AppState>>,
    item_ids: Vec<GlobalItemId>,
) -> Result<(), AppError> {
    state
        .read()
        .await
        .library()
        .unwrap()
        .write()
        .await
        .delete_items(item_ids)
        .await?;

    Ok(())
}

#[tauri::command]
async fn player_enqueue_song(
    state: State<'_, RwLock<AppState>>,
    id: GlobalItemId,
) -> Result<(), AppError> {
    let state = state.read().await;

    let library = state.library().unwrap().read().await;

    let song = library.all_songs.get(&id.1).await?;

    if let Some(song) = song {
        state.player().unwrap().lock().unwrap().enqueue(&song);

        Ok(())
    } else {
        Err(AppError::MissingSong(id.to_string()))
    }
}

#[tauri::command]
async fn player_set_context(
    state: State<'_, RwLock<AppState>>,
    context_id: GlobalItemId,
    play_index: usize,
) -> Result<(), AppError> {
    let state = state.read().await;

    let context = state
        .library()
        .unwrap()
        .read()
        .await
        .get_container_songs(&context_id)
        .await?
        .clone();

    let player = state.player().unwrap().lock().unwrap();

    player.stop();
    player.set_context((*context).clone(), context_id, play_index);

    Ok(())
}

#[tauri::command]
async fn player_action(state: State<'_, RwLock<AppState>>, action: Action) -> Result<(), ()> {
    state
        .read()
        .await
        .player()
        .unwrap()
        .lock()
        .unwrap()
        .do_action(action);
    Ok(())
}

#[tauri::command]
async fn player_get_state(state: State<'_, RwLock<AppState>>) -> Result<player::State, ()> {
    Ok(state
        .read()
        .await
        .player()
        .unwrap()
        .lock()
        .unwrap()
        .state
        .current())
}

#[tauri::command]
async fn agent_fetch(state: State<'_, RwLock<AppState>>, prompt: String) -> Result<String, ()> {
    Err(())
    // let state = state.read().await;

    // let settings = state.settings.clone();
    // let mut slskd =
    //     discovery::slskd::Client::new(settings.slskd.as_ref().unwrap().base_url.clone());
    // slskd
    //     .log_in("slskd".to_string(), "slskd".to_string())
    //     .await
    //     .unwrap();

    // let agent_settings = settings.agent.clone().unwrap();
    // let agent = discovery::agent::Agent::new(
    //     slskd,
    //     agent_settings.base_url,
    //     agent_settings.api_key,
    //     agent_settings.model,
    // );

    // Ok(agent.fetch(&prompt).await)
}

#[derive(Parser, Debug)]
#[command(version, about)]
struct Args {
    #[arg(long)]
    no_mpris: bool,

    #[arg(long)]
    no_sessions: bool,
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    #[cfg(target_os = "linux")]
    unsafe {
        // Fix frequent flickering on opacity transitions
        std::env::set_var("WEBKIT_DISABLE_DMABUF_RENDERER", "1");
    }

    let args = Args::parse();

    tracing_subscriber::fmt::init();

    tauri::Builder::default()
        .plugin(tauri_plugin_http::init())
        .plugin(tauri_plugin_fs::init())
        .plugin(tauri_plugin_dialog::init())
        .setup(move |app| {
            let (tx, _) = broadcast::channel(10);
            let state = AppState::new(app.handle().clone(), tx, !args.no_mpris, !args.no_sessions);
            state.settings.save();

            let state = RwLock::new(state);

            app.manage(state);

            Ok(())
        })
        .plugin(tauri_plugin_opener::init())
        .invoke_handler(tauri::generate_handler![
            dummy,
            check_saved_auth,
            log_in,
            log_out,
            library_clear_cache,
            library_get_album,
            library_get_albums,
            library_get_playlist,
            library_get_playlists,
            library_get_songs,
            library_do_playlist_action,
            library_set_item_image,
            library_edit_playlist,
            library_create_playlist,
            library_delete_items,
            player_enqueue_song,
            player_action,
            player_get_state,
            player_set_context,
            agent_fetch,
        ])
        .build(tauri::generate_context!())
        .expect("error building app")
        .run(|_app, event| match event {
            RunEvent::Exit => {
                println!("Exited1");
            }
            _ => {}
        });
}
