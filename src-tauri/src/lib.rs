mod app_state;
mod jellyfin;

use tauri::{Manager, State};
use tokio::sync::Mutex;

use crate::app_state::{AppError, AppState};

#[tauri::command]
async fn log_in(
    state: State<'_, Mutex<AppState>>,
    base_url: String,
    username: String,
    password: String,
) -> Result<(), AppError> {
    let mut state = state.lock().await;

    state.log_in(base_url, username, password).await?;

    Ok(())
}

#[tauri::command]
async fn log_out(state: State<'_, Mutex<AppState>>) -> Result<(), ()> {
    state.lock().await.log_out();

    Ok(())
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    tauri::Builder::default()
        .setup(|app| {
            app.manage(Mutex::new(AppState::new()));
            Ok(())
        })
        .plugin(tauri_plugin_opener::init())
        .invoke_handler(tauri::generate_handler![log_in, log_out])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
