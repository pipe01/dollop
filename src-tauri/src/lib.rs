mod app_state;
mod jellyfin;

use jellyfin_api::{BaseItemDtoQueryResult, BaseItemKind, ItemFields};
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
        .await
        .unwrap();

    Ok(resp)
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    tauri::Builder::default()
        .setup(|app| {
            app.manage(Mutex::new(AppState::new()));
            Ok(())
        })
        .plugin(tauri_plugin_opener::init())
        .invoke_handler(tauri::generate_handler![log_in, log_out, get_items])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
