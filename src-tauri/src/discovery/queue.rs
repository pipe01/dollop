use std::sync::Arc;

use serde::Serialize;
use tokio::{sync::Semaphore, task::JoinHandle};

use crate::{
    discovery::agent::Agent,
    events::{Event, EventChannel},
};
struct PendingItem {
    id: String,
    prompt: String,
    status: ItemStatus,
    handle: Option<JoinHandle<()>>,
}

impl PendingItem {
    fn run_item(&mut self, events: EventChannel, semaphore: Arc<Semaphore>, agent: Agent) {
        let prompt = self.prompt.clone();
        let id = self.id.clone();

        self.handle = Some(tokio::spawn(async move {
            let _permit = semaphore.acquire_owned().await.unwrap();

            agent
                .fetch(&prompt, move |status| {
                    events.send(Event::DownloadItemUpdate(id.clone(), status));
                })
                .await;
        }));
    }
}

#[derive(Clone, Serialize, Debug)]
pub enum ItemStatus {
    Queued,
    Thinking,
    SearchingFiles { query: String },
    QueueingDownload,
    DownloadingFiles { count: usize, progress: f32 },
    Done,
}

pub struct Queue {
    events: EventChannel,
    semaphore: Arc<Semaphore>,
    agent: Arc<Agent>,
    pending: Vec<PendingItem>,
}

impl Queue {
    pub fn new(max_concurrent: usize, agent: Arc<Agent>, events: EventChannel) -> Self {
        Self {
            events,
            agent,
            semaphore: Arc::new(Semaphore::new(max_concurrent)),
            pending: vec![],
        }
    }

    pub fn enqueue(&mut self, id: String, prompt: String) {
        let item = self.pending.push_mut(PendingItem {
            id: id.clone(),
            prompt: prompt.clone(),
            handle: None,
            status: ItemStatus::Queued,
        });

        let _ = self.events.send(Event::DownloadQueuedItem { id, prompt });

        item.run_item(
            self.events.clone(),
            self.semaphore.clone(),
            (*self.agent).clone(),
        );
    }
}
