use std::collections::VecDeque;
use std::sync::Mutex;
use tokio::sync::Notify;

pub struct AsyncQueue<T> {
    items: Mutex<VecDeque<T>>,
    notify: Notify,
}

impl<T> AsyncQueue<T> {
    pub fn new() -> Self {
        Self {
            items: Mutex::new(VecDeque::new()),
            notify: Notify::new(),
        }
    }

    pub fn push(&self, item: T) {
        self.items.lock().unwrap().push_back(item);
        self.notify.notify_one();
    }

    pub async fn pop(&self) -> T {
        loop {
            let next = self.items.lock().unwrap().pop_front();
            if let Some(item) = next {
                return item;
            }
            self.notify.notified().await;
        }
    }

    pub fn snapshot(&self) -> Vec<T>
    where
        T: Clone,
    {
        self.items.lock().unwrap().iter().cloned().collect()
    }
}
