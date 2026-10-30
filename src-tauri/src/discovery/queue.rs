use std::sync::Arc;

use tokio::{sync::Semaphore, task::JoinHandle};

use crate::discovery::agent::Agent;

struct PendingItem {
    id: String,
    prompt: String,
    handle: Option<JoinHandle<()>>,
    phase: ItemPhase,
}

impl PendingItem {
    fn run_item(&mut self, semaphore: Arc<Semaphore>, agent: Agent) {
        let prompt = self.prompt.clone();

        self.handle = Some(tokio::spawn(async move {
            let _permit = semaphore.acquire_owned().await.unwrap();

            agent.fetch(&prompt).await;
        }));
    }
}

enum ItemPhase {
    Queued,
    SearchingFiles(String),
    DownloadingFiles(usize, f32),
}

pub struct Queue {
    semaphore: Arc<Semaphore>,
    agent: Arc<Agent>,
    pending: Vec<PendingItem>,
}

impl Queue {
    pub fn new(max_concurrent: usize, agent: Arc<Agent>) -> Self {
        Self {
            agent,
            semaphore: Arc::new(Semaphore::new(max_concurrent)),
            pending: vec![],
        }
    }

    pub fn enqueue(&mut self, id: String, prompt: String) {
        let item = self.pending.push_mut(PendingItem {
            id,
            prompt,
            handle: None,
            phase: ItemPhase::Queued,
        });
        item.run_item(self.semaphore.clone(), (*self.agent).clone());
    }
}
