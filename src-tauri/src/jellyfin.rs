use gethostname::gethostname;
use jellyfin_api::{ApiError, ApiOpError, UserDto};
use std::env;
use thiserror::Error;
use tracing::warn;

#[derive(Error, Debug)]
pub enum JellyfinError {
    #[error("HTTP error: {0}")]
    TransportError(String),
    #[error("API error response status {status}: {body}")]
    ApiError { status: u16, body: String },
    #[error("Invalid credentials")]
    InvalidCredentials,
}

impl<T> From<ApiError<T>> for JellyfinError {
    fn from(value: ApiError<T>) -> Self {
        Self::ApiError {
            status: value.status,
            body: value.body,
        }
    }
}

impl<T: std::fmt::Debug> From<ApiOpError<T>> for JellyfinError {
    fn from(value: ApiOpError<T>) -> Self {
        match value {
            ApiOpError::Transport(http_error) => Self::TransportError(http_error.to_string()),
            ApiOpError::Api(api_error) => api_error.into(),
        }
    }
}

#[derive(Clone)]
pub struct Jellyfin {
    base_url: String,
    client: jellyfin_api::HttpClient,
    http_client: reqwest::Client,

    user: Option<UserDto>,
}

impl Jellyfin {
    pub fn new(base_url: String) -> Self {
        let http_client = Self::create_http_client(Self::get_headers(None));
        let client = Self::create_client(base_url.as_str(), http_client.clone());

        Self {
            base_url,
            client,
            http_client,
            user: None,
        }
    }

    pub fn base_url(&self) -> &String {
        &self.base_url
    }

    pub fn client(&self) -> &jellyfin_api::HttpClient {
        &self.client
    }

    pub fn http_client(&self) -> &reqwest::Client {
        &self.http_client
    }

    pub fn user(&self) -> Option<&UserDto> {
        self.user.as_ref()
    }

    pub fn user_id(&self) -> Option<String> {
        self.user.as_ref().and_then(|u| u.id.map(|i| i.to_string()))
    }

    fn get_headers(token: Option<&str>) -> reqwest::header::HeaderMap {
        let without_token = format!(
            r#"MediaBrowser Client="Dollop", Device="{}", DeviceId="123", Version="{}""#,
            gethostname().to_str().unwrap(),
            env!("CARGO_PKG_VERSION")
        );
        let full_value = if let Some(token) = token {
            format!(r#"{}, Token={}"#, without_token, token)
        } else {
            without_token
        };

        let mut headers = reqwest::header::HeaderMap::new();
        headers.insert("Authorization", full_value.parse().unwrap());
        headers
    }

    fn create_http_client(headers: reqwest::header::HeaderMap) -> reqwest::Client {
        let insecure_mode = env::var("HTTPS_INSECURE")
            .map(|v| v.parse().unwrap())
            .unwrap_or(false);

        if insecure_mode {
            warn!("HTTPS insecure mode enabled");
        }

        reqwest::Client::builder()
            .http1_only()
            .tls_danger_accept_invalid_certs(insecure_mode)
            .tls_danger_accept_invalid_hostnames(insecure_mode)
            .default_headers(headers)
            .build()
            .unwrap()
    }

    fn create_client(base_url: &str, http_client: reqwest::Client) -> jellyfin_api::HttpClient {
        let trimmed_url = base_url.trim_end_matches("/");

        jellyfin_api::HttpClient::with_client(http_client).with_base_url(trimmed_url)
    }

    pub async fn set_access_token(&mut self, token: String) -> Result<(), JellyfinError> {
        let http_client = Self::create_http_client(Self::get_headers(Some(token.as_str())));

        let new_client = Self::create_client(self.base_url.as_str(), http_client.clone());

        let user = new_client.get_current_user().await?;
        self.user = Some(user);
        self.client = new_client;
        self.http_client = http_client;

        Ok(())
    }

    pub async fn log_in_username(
        &mut self,
        username: String,
        password: String,
    ) -> Result<String, JellyfinError> {
        let req = jellyfin_api::AuthenticateUserByNameRequest {
            username: Some(Some(username)),
            pw: Some(Some(password)),
        };

        let resp = self
            .client
            .authenticate_user_by_name(req)
            .await
            .map_err(|err| match err {
                ApiOpError::Api(ApiError { status: 401, .. }) => JellyfinError::InvalidCredentials,
                _ => err.into(),
            })?;

        let token = resp.access_token.unwrap().unwrap();
        self.set_access_token(token.clone()).await?;

        Ok(token)
    }
}
