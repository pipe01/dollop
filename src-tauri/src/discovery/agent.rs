use std::{
    path::{Path, PathBuf},
    time::Duration,
};

use rig::{
    AgentBuilder,
    providers::openai::OpenAIConfig,
    rig_reqwest,
    schemars::{self, JsonSchema},
    tool::{Tool, ToolContext},
};
use serde::{Deserialize, Serialize};
use tracing::debug;

use crate::discovery::slskd::{self, SearchRequest};

#[derive(Serialize)]
struct SlskdSearchResponseFile {
    name: String,
    idx: usize,
}

#[derive(Serialize)]
struct SlskdSearchResponse {
    file_count: usize,
    queue_length: usize,
    upload_speed: usize,
    token: usize,
    directory: String,
    files: Vec<SlskdSearchResponseFile>,
}

impl From<slskd::dto::search::Response> for SlskdSearchResponse {
    fn from(value: slskd::dto::search::Response) -> Self {
        let filenames: Vec<String> = value
            .files
            .iter()
            .map(|f| f.filename.replace('\\', "/"))
            .collect();

        let mut directory =
            PathBuf::from(&filenames.first().cloned().unwrap_or_else(|| "".to_string()));
        directory.pop();

        Self {
            file_count: value.file_count as usize,
            directory: directory.to_str().unwrap().to_string(),
            files: filenames
                .into_iter()
                .enumerate()
                .map(|(i, f)| SlskdSearchResponseFile {
                    name: Path::new(&f)
                        .file_name()
                        .unwrap()
                        .to_str()
                        .unwrap()
                        .to_string(),
                    idx: i,
                })
                .collect(),
            queue_length: value.queue_length as usize,
            token: value.token as usize,
            upload_speed: value.upload_speed as usize,
        }
    }
}

const PAGE_SIZE: usize = 15;

#[derive(Serialize)]
struct SlskdSearchResults {
    total_pages: usize,
    responses: Vec<SlskdSearchResponse>,
}

#[derive(Serialize, Deserialize, Debug, rig::ContextValue)]
struct SearchID(String);

#[derive(Serialize, Deserialize, Debug, JsonSchema)]
struct SlskdSearchToolArgs {
    /// The textual query to search.
    query: String,

    /// This tool will return results in pages of results, where each result is a user's folder.
    /// If you feel like the results of a given page aren't satisfactory, you may request consecutive pages
    /// in order to see more results. The number of total pages is determined by the total_pages field.
    page: usize,
}

struct SlskdSearchTool(slskd::Client);

impl Tool for SlskdSearchTool {
    const NAME: &'static str = "soulseek_search";
    type Args = SlskdSearchToolArgs;
    type Output = SlskdSearchResults;
    type Error = slskd::Error;

    fn description(&self) -> String {
        "Runs a search in the Soulseek network".to_string()
    }

    fn parameters(&self) -> serde_json::Value {
        schemars::schema_for!(Self::Args).to_value()
    }

    async fn call(
        &self,
        ctx: &mut ToolContext,
        args: Self::Args,
    ) -> Result<Self::Output, Self::Error> {
        debug!(?args, "called slskd tool");

        // let search_start = self
        //     .0
        //     .start_search(SearchRequest {
        //         search_text: args.query,
        //         ..Default::default()
        //     })
        //     .await?;
        // let search_id = search_start.id.unwrap();
        let search_id = "f172c92e-e4c0-4213-9efd-141e4e4e60c5".to_string();

        ctx.insert_result(SearchID(search_id.clone())).unwrap();

        let mut interval = tokio::time::interval(Duration::from_secs(7));
        loop {
            interval.tick().await;

            debug!("Checking search results");

            let search = self.0.get_search(&search_id).await.unwrap();
            if search.is_complete {
                debug!(file_count = search.file_count, "Done");

                let page = SlskdSearchResults {
                    total_pages: search.responses.len().div_ceil(PAGE_SIZE),
                    responses: search
                        .responses
                        .into_iter()
                        .skip(args.page * PAGE_SIZE)
                        .take(PAGE_SIZE)
                        .map(Into::into)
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

struct SlskdEnqueueTool(slskd::Client);

impl Tool for SlskdEnqueueTool {
    const NAME: &'static str = "soulseek_queue";
    type Args = SlskdEnqueueToolArgs;
    type Output = ();
    type Error = slskd::Error;

    fn description(&self) -> String {
        "Queues a batch of items to be downloaded".to_string()
    }

    fn parameters(&self) -> serde_json::Value {
        schemars::schema_for!(Self::Args).to_value()
    }

    async fn call(
        &self,
        ctx: &mut ToolContext,
        args: Self::Args,
    ) -> Result<Self::Output, Self::Error> {
        let search_id: SearchID = ctx.result().unwrap().unwrap();

        debug!(?search_id, ?args, "Queueing downloads");

        let search = self.0.get_search(&search_id.0).await.unwrap();
        if search.is_complete {
            return Ok(());
        }

        todo!()
    }
}

pub struct Agent {
    slskd: slskd::Client,

    agent: rig::Agent,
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

        Self {
            slskd: slskd.clone(),
            agent: AgentBuilder::new(model)
                .preamble(include_str!("prompts/get.txt"))
                .tool(SlskdSearchTool(slskd.clone()))
                .tool(SlskdEnqueueTool(slskd))
                .build(),
        }
    }

    pub async fn test(&self) {
        let response = self
            .agent
            .prompt("get Blanc by Aimer")
            .max_turns(5)
            .await
            .unwrap();

        println!("{}", response.output());
    }
}
