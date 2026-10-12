use std::collections::BTreeMap;

use gethostname::gethostname;

#[tauri::command]
async fn log_in(base_url: String, username: String, password: String) -> String {
    let http_client = reqwest::Client::builder()
        .danger_accept_invalid_certs(true)
        .build()
        .unwrap();

    let mut headers = BTreeMap::new();
    headers.insert(
        "Authorization".to_string(),
        format!(
            r#"MediaBrowser Client="Dollop", Device="{}", DeviceId="123", Version="{}""#,
            gethostname().to_str().unwrap(),
            env!("CARGO_PKG_VERSION")
        )
        .to_string(),
    );

    let client = jellyfin::HttpClient::with_client(http_client)
        .with_base_url(base_url)
        .with_headers(headers);
    let req = jellyfin::AuthenticateUserByNameRequest {
        username: Some(Some(username)),
        pw: Some(Some(password)),
    };

    let resp = client.authenticate_user_by_name(req).await;

    if let Ok(result) = resp {
        result
            .user
            .unwrap()
            .unwrap()
            .name
            .unwrap()
            .unwrap()
            .to_string()
    } else {
        format!("{:?}", resp.err()).to_string()
    }
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    tauri::Builder::default()
        .plugin(tauri_plugin_opener::init())
        .invoke_handler(tauri::generate_handler![log_in])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
