use gethostname::gethostname;
use jellyfin_api::{ApiError, ApiOpError, UserDto};
use std::{collections::BTreeMap, env};
use thiserror::Error;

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
            ApiOpError::Transport(http_error) => {
                JellyfinError::TransportError(http_error.to_string())
            }
            ApiOpError::Api(api_error) => api_error.into(),
        }
    }
}

pub struct Jellyfin {
    base_url: String,
    client: jellyfin_api::HttpClient,

    user: Option<UserDto>,
}

impl Jellyfin {
    pub fn new(base_url: String) -> Self {
        let client = Self::create_client(base_url.as_str(), Self::get_headers(None));

        Self {
            base_url,
            client,
            user: None,
        }
    }

    pub fn client(&self) -> &jellyfin_api::HttpClient {
        &self.client
    }

    pub fn user(&self) -> Option<&UserDto> {
        self.user.as_ref()
    }

    fn get_headers(token: Option<&str>) -> BTreeMap<String, String> {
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

        let mut headers = BTreeMap::new();
        headers.insert("Authorization".to_string(), full_value.to_string());
        headers
    }

    fn create_client(
        base_url: &str,
        headers: BTreeMap<String, String>,
    ) -> jellyfin_api::HttpClient {
        let insecure_mode = env::var("HTTPS_INSECURE")
            .map(|v| v.parse().unwrap())
            .unwrap_or(false);

        let http_client = reqwest::Client::builder()
            .tls_danger_accept_invalid_certs(insecure_mode)
            .build()
            .unwrap();

        jellyfin_api::HttpClient::with_client(http_client)
            .with_base_url(base_url)
            .with_headers(headers)
    }

    pub async fn set_access_token(&mut self, token: String) -> Result<(), JellyfinError> {
        let new_client = Self::create_client(
            self.base_url.as_str(),
            Self::get_headers(Some(token.as_str())),
        );

        let user = new_client.get_current_user().await?;
        self.user = Some(user);
        self.client = new_client;

        Ok(())
    }

    pub async fn log_in_username(
        &mut self,
        username: String,
        password: String,
    ) -> Result<(), JellyfinError> {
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

        self.set_access_token(resp.access_token.unwrap().unwrap())
            .await?;

        Ok(())
    }
}
