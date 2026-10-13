mod jellyfin;

use std::collections::BTreeMap;

use gethostname::gethostname;

#[tauri::command]
async fn log_in(base_url: String, username: String, password: String) -> String {
    "".to_string()
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    tauri::Builder::default()
        .plugin(tauri_plugin_opener::init())
        .invoke_handler(tauri::generate_handler![log_in])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
