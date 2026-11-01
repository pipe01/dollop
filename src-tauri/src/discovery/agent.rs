use std::{collections::HashMap, path::PathBuf, sync::Arc, time::Duration};

use rig::{
    AgentBuilder, Model,
    providers::openai::OpenAIConfig,
    rig_reqwest,
    schemars::{self, JsonSchema},
    tool::{Tool, ToolContext},
};
use serde::{Deserialize, Serialize};
use thiserror::Error;
use tokio::sync::Mutex;
use tracing::{debug, error};

use crate::discovery::{
    queue::ItemStatus,
    slskd::{
        self, SearchRequest,
        dto::transfer::{EnqueueDownloadBatchItem, EnqueueDownloadBatchRequest},
    },
};

#[derive(Serialize, Clone)]
struct SlskdSearchResponseFile {
    name: String,
    idx: usize,

    #[serde(skip)]
    size: usize,
    #[serde(skip)]
    full_path: String,
}

#[derive(Serialize, Clone)]
struct SlskdSearchResponseFolder {
    token: usize,
    path: String,
    file_count: usize,
    files: Vec<SlskdSearchResponseFile>,

    #[serde(skip)]
    username: String,
}

fn get_response_folders(
    resp: &slskd::dto::search::Response,
    folder_counter: &mut usize,
) -> Vec<SlskdSearchResponseFolder> {
    let mut folders: HashMap<String, SlskdSearchResponseFolder> = HashMap::new();

    for f in (&resp.files).into_iter() {
        let filename = PathBuf::from(f.filename.replace('\\', "/"));
        let folder_path = filename.parent().unwrap().to_str().unwrap().to_string();

        let folder = folders.entry(folder_path.clone()).or_insert_with(|| {
            *folder_counter += 1;

            SlskdSearchResponseFolder {
                file_count: 0,
                files: vec![],
                token: *folder_counter,
                path: folder_path.clone(),
                username: resp.username.clone(),
            }
        });

        folder.files.push(SlskdSearchResponseFile {
            idx: folder.files.len(),
            full_path: f.filename.clone(),
            name: filename.file_name().unwrap().to_str().unwrap().to_string(),
            size: f.size as usize,
        });
        folder.file_count += 1;
    }

    folders.into_values().collect()
}

const PAGE_SIZE: usize = 15;

struct ToolState {
    results: Option<Vec<SlskdSearchResponseFolder>>,
}

#[derive(Debug, Error)]
pub enum SlskdToolError {
    #[error("slskd error: {0}")]
    Slskd(#[from] slskd::Error),

    #[error("unknown token {token}; current search has tokens 1..{range}")]
    UnknownToken { token: usize, range: usize },

    #[error("index {index} out of range; response has 0..{valid}")]
    BadIndex { index: usize, valid: usize },
}

#[derive(Serialize)]
struct SlskdSearchToolOutput {
    total_pages: usize,
    folders: Vec<SlskdSearchResponseFolder>,
}

#[derive(Serialize, Deserialize, Debug, JsonSchema)]
struct SlskdSearchToolArgs {
    /// The textual query to search.
    query: String,

    /// This tool will return results in pages of results, where each result is a user's folder.
    /// If you feel like the results of a given page aren't satisfactory, you may request consecutive pages
    /// in order to see more results. The number of total pages is determined by the total_pages field.
    page: usize,
}

struct SlskdSearchTool<F: Fn(ItemStatus) -> () + Sync + Send> {
    slskd: slskd::Client,
    tool_state: Arc<Mutex<ToolState>>,
    state_cb: Arc<F>,
}

impl<F: Fn(ItemStatus) -> () + Sync + Send> Tool for SlskdSearchTool<F> {
    const NAME: &'static str = "soulseek_search";
    type Args = SlskdSearchToolArgs;
    type Output = SlskdSearchToolOutput;
    type Error = SlskdToolError;

    fn description(&self) -> String {
        "Runs a search in the Soulseek network".to_string()
    }

    fn parameters(&self) -> serde_json::Value {
        schemars::schema_for!(Self::Args).to_value()
    }

    async fn call(
        &self,
        _ctx: &mut ToolContext,
        args: Self::Args,
    ) -> Result<Self::Output, Self::Error> {
        debug!(?args, "called slskd tool");

        (self.state_cb)(ItemStatus::SearchingFiles {
            query: args.query.clone(),
        });

        let search_start = self
            .slskd
            .start_search(SearchRequest {
                search_text: args.query,
                ..Default::default()
            })
            .await?;
        let search_id = search_start.id.unwrap();

        let mut interval = tokio::time::interval(Duration::from_secs(7));
        loop {
            interval.tick().await;

            debug!("Checking search results");

            let mut search = self.slskd.get_search(&search_id).await.unwrap();
            if search.is_complete {
                debug!(file_count = search.file_count, "Done");

                let mut folder_counter = 0;

                search.responses.sort_by_key(|f| f.queue_length);
                search.responses.sort_by_key(|f| -(f.upload_speed as i32));

                let folders: Vec<SlskdSearchResponseFolder> = search
                    .responses
                    .iter()
                    .flat_map(|r| get_response_folders(r, &mut folder_counter))
                    .collect();

                self.tool_state.lock().await.results = Some(folders.clone());

                let page = SlskdSearchToolOutput {
                    total_pages: folders.len().div_ceil(PAGE_SIZE),
                    folders: folders
                        .into_iter()
                        .skip(args.page * PAGE_SIZE)
                        .take(PAGE_SIZE)
                        .collect(),
                };

                return Ok(page);
            }
        }
    }
}

#[derive(Serialize, Deserialize, Debug, JsonSchema)]
struct SlskdEnqueueToolArgs {
    /// The unique token that identifies the search result.
    token: usize,

    /// Array of indices of files to download within the search result.
    files: Vec<usize>,
}

struct SlskdEnqueueTool<F: Fn(ItemStatus) -> () + Sync + Send> {
    slskd: slskd::Client,
    tool_state: Arc<Mutex<ToolState>>,
    state_cb: Arc<F>,
}

impl<F: Fn(ItemStatus) -> () + Sync + Send> Tool for SlskdEnqueueTool<F> {
    const NAME: &'static str = "soulseek_queue";
    type Args = SlskdEnqueueToolArgs;
    type Output = ();
    type Error = SlskdToolError;

    fn description(&self) -> String {
        "Queues a batch of items to be downloaded".to_string()
    }

    fn parameters(&self) -> serde_json::Value {
        schemars::schema_for!(Self::Args).to_value()
    }

    async fn call(
        &self,
        _ctx: &mut ToolContext,
        args: Self::Args,
    ) -> Result<Self::Output, Self::Error> {
        let state = self.tool_state.lock().await;
        let folders = state.results.as_ref().expect("Failed to get search data");

        debug!(?args, "Queueing downloads");

        (self.state_cb)(ItemStatus::QueueingDownload);

        let folder = folders
            .iter()
            .find(|f| f.token == args.token)
            .ok_or_else(|| SlskdToolError::UnknownToken {
                token: args.token,
                range: folders.len(),
            })?;

        for i in &args.files {
            if *i >= folder.files.len() {
                return Err(SlskdToolError::BadIndex {
                    index: *i,
                    valid: folder.files.len() - 1,
                });
            }
        }

        self.slskd
            .enqueue_batch(EnqueueDownloadBatchRequest {
                username: folder.username.clone(),
                files: args
                    .files
                    .iter()
                    .map(|i| EnqueueDownloadBatchItem {
                        filename: folder.files[*i].full_path.clone(),
                        size: folder.files[*i].size,
                    })
                    .collect(),
            })
            .await
            .inspect_err(|err| error!(?err, "Failed to enqueue batch"))?;

        (self.state_cb)(ItemStatus::DownloadingFiles {
            count: args.files.len(),
            progress: 0.0,
        });

        Ok(())
    }
}

#[derive(Clone)]
pub struct Agent {
    slskd: slskd::Client,
    model: Model<rig::providers::openai::wire::Chat>,
}

impl Agent {
    pub fn new(slskd: slskd::Client, base_url: String, api_key: String, model: String) -> Self {
        debug!(base_url, model, "Initialized agent");

        let model = OpenAIConfig::new(api_key)
            .with_base_url(base_url)
            .connect(rig_reqwest::ReqwestClient::from(
                reqwest::Client::builder()
                    .tls_danger_accept_invalid_certs(true)
                    .build()
                    .unwrap(),
            ))
            .chat(model);

        Self { slskd, model }
    }

    pub async fn fetch(
        &self,
        prompt: &str,
        cb: impl Fn(ItemStatus) -> () + Send + Sync + 'static,
    ) -> String {
        cb(ItemStatus::Thinking);

        let cb = Arc::new(cb);

        let shared = Arc::new(Mutex::new(ToolState { results: None }));

        let agent = AgentBuilder::new(self.model.clone())
            .preamble(include_str!("prompts/get.txt"))
            .tool(SlskdSearchTool {
                slskd: self.slskd.clone(),
                tool_state: shared.clone(),
                state_cb: cb.clone(),
            })
            .tool(SlskdEnqueueTool {
                slskd: self.slskd.clone(),
                tool_state: shared,
                state_cb: cb.clone(),
            })
            .build();

        let response = agent.prompt(prompt).max_turns(6).await.unwrap();
        response.output()
    }
}
