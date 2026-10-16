mod app_state;
mod jellyfin;
mod library;
mod queue_player;

use tauri::{Manager, State};
use tokio::sync::Mutex;
use tracing::info;

use crate::{
    app_state::{AppError, AppState},
    library::{Album, GlobalItemId, Song},
    queue_player::PlayerAction,
};

#[tauri::command]
async fn log_in(
    state: State<'_, Mutex<AppState>>,
    base_url: String,
    username: String,
    password: String,
) -> Result<(), AppError> {
    let mut state = state.lock().await;

    if state.jellyfin().is_some() {
        return Ok(());
    }

    state.log_in(base_url, username, password).await?;

    Ok(())
}

#[tauri::command]
async fn log_out(state: State<'_, Mutex<AppState>>) -> Result<(), ()> {
    state.lock().await.log_out();

    Ok(())
}

#[tauri::command]
async fn library_clear_cache(state: State<'_, Mutex<AppState>>) -> Result<(), ()> {
    state.lock().await.library_mut().unwrap().clear();

    Ok(())
}

#[tauri::command]
async fn library_get_album(
    state: State<'_, Mutex<AppState>>,
    id: GlobalItemId,
) -> Result<Option<Album>, AppError> {
    let mut state = state.lock().await;

    Ok(state.library_mut().unwrap().albums().lookup(&id).cloned())
}

#[tauri::command]
async fn library_get_albums(
    state: State<'_, Mutex<AppState>>,
    start_index: usize,
    limit: usize,
) -> Result<(Vec<Album>, usize), AppError> {
    let mut state = state.lock().await;
    let albums = state.library_mut().unwrap().albums();

    let items = albums
        .get_items(start_index, limit)
        .await?
        .into_iter()
        .cloned()
        .collect();

    let total = albums.total_count().unwrap_or(0);

    Ok((items, total))
}

#[tauri::command]
async fn library_get_album_songs(
    state: State<'_, Mutex<AppState>>,
    album_id: GlobalItemId,
) -> Result<Vec<Song>, AppError> {
    let mut state = state.lock().await;

    let album = state
        .library_mut()
        .unwrap()
        .albums()
        .lookup(&album_id)
        .cloned();

    if let Some(album) = album {
        Ok(state
            .library_mut()
            .unwrap()
            .get_container_songs(&album)
            .await?
            .clone())
    } else {
        Err(AppError::MissingSong("".to_string()))
    }
}

#[tauri::command]
async fn play_song(state: State<'_, Mutex<AppState>>, id: GlobalItemId) -> Result<(), AppError> {
    let state = state.lock().await;

    let song = state
        .library()
        .unwrap()
        .get_song(&id)
        .ok_or_else(|| AppError::MissingSong(id.to_string()))?;

    state.player().unwrap().enqueue(song).await;

    info!("Playing song");

    Ok(())
}

#[tauri::command]
async fn player_action(state: State<'_, Mutex<AppState>>, action: PlayerAction) -> Result<(), ()> {
    state.lock().await.player().unwrap().do_action(action).await;
    Ok(())
}

#[tauri::command]
async fn player_get_state(state: State<'_, Mutex<AppState>>) -> Result<queue_player::State, ()> {
    Ok(state.lock().await.player().unwrap().state())
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    tracing_subscriber::fmt::init();

    tauri::Builder::default()
        .setup(|app| {
            app.manage(Mutex::new(AppState::new(app.handle().clone())));
            Ok(())
        })
        .plugin(tauri_plugin_opener::init())
        .invoke_handler(tauri::generate_handler![
            log_in,
            log_out,
            library_clear_cache,
            library_get_album,
            library_get_albums,
            library_get_album_songs,
            play_song,
            player_action,
            player_get_state,
        ])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
