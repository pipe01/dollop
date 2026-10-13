use gethostname::gethostname;
use std::collections::BTreeMap;

pub struct Jellyfin {
    base_url: String,
    client: jellyfin_api::HttpClient,

    username: Option<String>,
}

impl Jellyfin {
    pub fn new(base_url: String) -> Self {
        let client = Self::create_client(base_url.as_str(), Self::get_headers(None));

        Self {
            base_url: base_url.into(),
            client,
            username: None,
        }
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
        jellyfin_api::HttpClient::new()
            .with_base_url(base_url)
            .with_headers(headers)
    }

    pub async fn set_access_token(&mut self, token: String) -> anyhow::Result<()> {
        let new_client = Self::create_client(
            self.base_url.as_str(),
            Self::get_headers(Some(token.as_str())),
        );

        let user = new_client.get_current_user().await?;
        self.username = Some(user.name.unwrap().unwrap());
        self.client = new_client;

        Ok(())
    }

    pub async fn log_in_username(
        &mut self,
        username: String,
        password: String,
    ) -> anyhow::Result<()> {
        let req = jellyfin_api::AuthenticateUserByNameRequest {
            username: Some(Some(username)),
            pw: Some(Some(password)),
        };

        let resp = self.client.authenticate_user_by_name(req).await?;

        self.set_access_token(resp.access_token.unwrap().unwrap())
            .await?;

        Ok(())
    }
}
