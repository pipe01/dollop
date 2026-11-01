use reqwest::{StatusCode, header};
use serde::{Deserialize, Serialize};
use thiserror::Error;

#[derive(Error, Debug)]
pub enum Error {
    #[error("HTTP error: {0}")]
    Http(#[from] reqwest::Error),
    #[error("Got HTTP response status {0}")]
    ErrorStatus(StatusCode),
}

/// https://github.com/slskd/slskd/blob/2b827344d11e7490b323defa898264cadbdb6089/src/slskd/Search/API/DTO/SearchRequest.cs#L43
#[derive(Serialize, Default)]
#[serde(rename_all = "camelCase")]
pub struct SearchRequest {
    pub id: Option<String>,
    pub file_limit: Option<u32>,
    pub filter_responses: Option<bool>,
    pub maximum_peer_queue_length: Option<u32>,
    pub minimum_peer_upload_speed: Option<u32>,
    pub minimum_response_file_count: Option<u32>,
    pub response_limit: Option<u32>,
    pub search_text: String,
    pub search_timeout: Option<u32>,
}

pub mod dto {
    pub mod search {
        use bitflags::bitflags;
        use chrono::{DateTime, Utc};
        use serde::{Deserialize, de::Visitor};

        bitflags! {
            /// https://github.com/jpdillingham/Soulseek.NET/blob/7143b8f86753a923e85a74459ea09e19f1fac1f5/src/SearchStates.cs#L32
            pub struct SearchStates: u32 {
                const None = 0;
                const Requested = 1;
                const InProgress = 2;
                const Completed = 4;
                const Cancelled = 8;
                const TimedOut = 16;
                const ResponseLimitReached = 32;
                const FileLimitReached = 64;
                const Errored = 128;
                const Queued = 256;
            }
        }

        impl<'de> Deserialize<'de> for SearchStates {
            fn deserialize<D>(deserializer: D) -> Result<Self, D::Error>
            where
                D: serde::Deserializer<'de>,
            {
                struct SearchStatesVisitor;

                impl<'de> Visitor<'de> for SearchStatesVisitor {
                    type Value = SearchStates;

                    fn expecting(&self, formatter: &mut std::fmt::Formatter) -> std::fmt::Result {
                        formatter.write_str("a search state")
                    }

                    fn visit_str<E>(self, v: &str) -> Result<Self::Value, E>
                    where
                        E: serde::de::Error,
                    {
                        v.split(',')
                            .map(|p| match p.trim() {
                                "None" => Some(SearchStates::None),
                                "Requested" => Some(SearchStates::Requested),
                                "InProgress" => Some(SearchStates::InProgress),
                                "Completed" => Some(SearchStates::Completed),
                                "Cancelled" => Some(SearchStates::Cancelled),
                                "TimedOut" => Some(SearchStates::TimedOut),
                                "ResponseLimitReached" => Some(SearchStates::ResponseLimitReached),
                                "FileLimitReached" => Some(SearchStates::FileLimitReached),
                                "Errored" => Some(SearchStates::Errored),
                                "Queued" => Some(SearchStates::Queued),
                                _ => None,
                            })
                            .reduce(|ac, e| match (ac, e) {
                                (None, _) => None,
                                (_, None) => None,
                                (Some(a), Some(b)) => Some(a | b),
                            })
                            .flatten()
                            .ok_or_else(|| E::custom(format!("invalid search state: {}", v)))
                    }
                }

                deserializer.deserialize_string(SearchStatesVisitor)
            }
        }

        /// https://github.com/slskd/slskd/blob/2b827344d11e7490b323defa898264cadbdb6089/src/slskd/Search/Types/File.cs#L37
        #[derive(Deserialize)]
        #[serde(rename_all = "camelCase")]
        #[allow(dead_code)]
        pub struct File {
            pub bit_depth: Option<u32>,
            pub bit_rate: Option<u32>,
            pub code: u32,
            pub extension: String,
            pub filename: String,
            pub is_variable_bitrate: Option<bool>,
            pub length: Option<u32>,
            pub sample_rate: Option<u32>,
            pub size: u64,
            pub is_locked: bool,
        }

        /// https://github.com/slskd/slskd/blob/2b827344d11e7490b323defa898264cadbdb6089/src/slskd/Search/Types/Response.cs#L38
        #[derive(Deserialize)]
        #[serde(rename_all = "camelCase")]
        #[allow(dead_code)]
        pub struct Response {
            pub file_count: u32,
            pub files: Vec<File>,
            pub has_free_upload_slot: bool,
            pub locked_file_count: u32,
            pub locked_files: Vec<File>,
            pub queue_length: u64,
            pub token: u32,
            pub upload_speed: u32,
            pub username: String,
        }

        /// https://github.com/slskd/slskd/blob/2b827344d11e7490b323defa898264cadbdb6089/src/slskd/Search/Types/Search.cs#L43
        #[derive(Deserialize)]
        #[serde(rename_all = "camelCase")]
        #[allow(dead_code)]
        pub struct Search {
            pub ended_at: Option<DateTime<Utc>>,
            pub file_count: u32,
            pub id: Option<String>,
            pub is_complete: bool,
            pub locked_file_count: u32,
            pub response_count: u32,
            pub responses: Vec<Response>,
            pub search_text: String,
            pub started_at: DateTime<Utc>,
            pub state: SearchStates,
            pub token: u32,
        }
    }

    pub mod transfer {
        use serde::Serialize;

        /// https://github.com/slskd/slskd/blob/2b827344d11e7490b323defa898264cadbdb6089/src/slskd/Transfers/API/DTO/EnqueueDownloadBatchRequest.cs#L43
        #[derive(Serialize)]
        pub struct EnqueueDownloadBatchRequest {
            pub username: String,
            pub files: Vec<EnqueueDownloadBatchItem>,
        }

        /// https://github.com/slskd/slskd/blob/2b827344d11e7490b323defa898264cadbdb6089/src/slskd/Transfers/API/DTO/EnqueueDownloadBatchRequest.cs#L83
        #[derive(Serialize)]
        pub struct EnqueueDownloadBatchItem {
            pub filename: String,
            pub size: usize,
        }
    }
}

#[derive(Clone)]
pub struct Client {
    base_url: String,
    http: reqwest::Client,
    is_authed: bool,
}

impl Client {
    pub fn new(base_url: String) -> Self {
        Self {
            base_url,
            http: reqwest::Client::new(),
            is_authed: false,
        }
    }

    pub async fn log_in(&mut self, username: String, password: String) -> Result<(), Error> {
        /// https://github.com/slskd/slskd/blob/2b827344d11e7490b323defa898264cadbdb6089/src/slskd/Core/API/DTO/LoginRequest.cs#L35
        #[derive(Serialize)]
        struct LoginRequest {
            username: String,
            password: String,
        }

        /// https://github.com/slskd/slskd/blob/2b827344d11e7490b323defa898264cadbdb6089/src/slskd/Core/API/DTO/TokenResponse.cs#L42
        #[derive(Deserialize)]
        struct TokenResponse {
            token: String,
        }

        let response = self
            .http
            .post(self.base_url.clone() + "/api/v0/session")
            .json(&LoginRequest { username, password })
            .send()
            .await?;

        if !response.status().is_success() {
            return Err(Error::ErrorStatus(response.status()));
        }

        let token_resp: TokenResponse = response.json().await.unwrap();
        self.set_auth(&token_resp.token).await?;

        Ok(())
    }

    pub async fn set_auth(&mut self, api_token: &str) -> Result<(), Error> {
        let mut headers = header::HeaderMap::new();
        let mut auth_value =
            header::HeaderValue::from_str(&format!("Bearer {}", api_token)).unwrap();
        auth_value.set_sensitive(true);
        headers.insert(header::AUTHORIZATION, auth_value);

        let mut copy = self.clone();
        copy.http = reqwest::Client::builder()
            .default_headers(headers)
            .build()
            .expect("http client with auth");
        copy.check().await?;

        *self = copy;
        self.is_authed = true;

        Ok(())
    }

    async fn check(&self) -> Result<bool, Error> {
        let response = self
            .http
            .post(self.base_url.clone() + "/api/v0/session")
            .send()
            .await?;

        Ok(response.status().is_success())
    }

    pub async fn start_search(&self, request: SearchRequest) -> Result<dto::search::Search, Error> {
        let response = self
            .http
            .post(self.base_url.clone() + "/api/v0/searches")
            .json(&request)
            .send()
            .await?;

        if !response.status().is_success() {
            return Err(Error::ErrorStatus(response.status()));
        }

        Ok(response.json().await.unwrap())
    }

    pub async fn get_search(&self, id: &str) -> Result<dto::search::Search, Error> {
        let response = self
            .http
            .get(format!(
                "{}/api/v0/searches/{id}?includeResponses=true",
                self.base_url.clone()
            ))
            .send()
            .await?;

        if !response.status().is_success() {
            return Err(Error::ErrorStatus(response.status()));
        }

        Ok(response.json().await.unwrap())
    }

    pub async fn enqueue_batch(
        &self,
        request: dto::transfer::EnqueueDownloadBatchRequest,
    ) -> Result<(), Error> {
        let response = self
            .http
            .post(self.base_url.clone() + "/api/v0/transfers/downloads/batches")
            .json(&request)
            .send()
            .await?;

        if !response.status().is_success() {
            return Err(Error::ErrorStatus(response.status()));
        }

        Ok(())
    }
}
