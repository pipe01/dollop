mod app_state;
mod jellyfin;
mod queue_player;
mod url_player;

use std::time::Duration;

use jellyfin_api::{BaseItemDtoQueryResult, BaseItemKind, ItemFields};
use tauri::{Manager, State};
use tokio::sync::Mutex;
use tracing::info;

use crate::{
    app_state::{AppError, AppState},
    queue_player::QueuedTrack,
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
async fn get_items(
    state: State<'_, Mutex<AppState>>,
    include_types: Vec<BaseItemKind>,
    album_ids: Option<Vec<String>>,
) -> Result<BaseItemDtoQueryResult, AppError> {
    let state = state.lock().await;
    let jf = state.jellyfin().unwrap();
    let user_id = jf.user().unwrap().id.unwrap().to_string();

    let resp = jf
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
            Some(include_types),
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
            album_ids,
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
        .await
        .unwrap();

    Ok(resp)
}

#[tauri::command]
async fn play_song(state: State<'_, Mutex<AppState>>, id: String) -> Result<(), AppError> {
    let mut state = state.lock().await;

    let url = format!(
        "{}/Audio/{}/stream",
        state.jellyfin().unwrap().base_url(),
        id
    );

    state
        .player()
        .unwrap()
        .enqueue(QueuedTrack {
            id,
            url,
            duration: Duration::ZERO,
        })
        .await;

    info!("Playing song");

    Ok(())
}

#[tauri::command]
async fn player_play(state: State<'_, Mutex<AppState>>) -> Result<(), ()> {
    state.lock().await.player().unwrap().player().play();
    Ok(())
}

#[tauri::command]
async fn player_pause(state: State<'_, Mutex<AppState>>) -> Result<(), ()> {
    state.lock().await.player().unwrap().player().pause();
    Ok(())
}

#[tauri::command]
async fn player_set_volume(state: State<'_, Mutex<AppState>>, volume: f32) -> Result<(), ()> {
    state
        .lock()
        .await
        .player()
        .unwrap()
        .player()
        .set_volume(volume);
    Ok(())
}

#[tauri::command]
async fn player_get_state(state: State<'_, Mutex<AppState>>) -> Result<url_player::State, ()> {
    Ok(state.lock().await.player().unwrap().player().state())
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    tracing_subscriber::fmt::init();

    tauri::Builder::default()
        .setup(|app| {
            app.manage(Mutex::new(AppState::new()));
            Ok(())
        })
        .plugin(tauri_plugin_opener::init())
        .invoke_handler(tauri::generate_handler![
            log_in,
            log_out,
            get_items,
            play_song,
            player_play,
            player_pause,
            player_set_volume,
            player_get_state,
        ])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
