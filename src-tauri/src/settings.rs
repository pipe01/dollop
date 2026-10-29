use std::ops::Deref;
use std::ops::DerefMut;

use directories::ProjectDirs;
use serde::{Deserialize, Serialize};
use tracing::error;

#[derive(Serialize, Deserialize, PartialEq, Debug, Default, Clone)]
pub struct SlskdSettings {
    pub base_url: String,
    pub api_key: String,
}

#[derive(Serialize, Deserialize, PartialEq, Debug, Default, Clone)]
pub struct AgentSettings {
    pub base_url: String,
    pub api_key: String,
    pub model: String,
}

#[derive(Serialize, Deserialize, PartialEq, Debug, Default, Clone)]
pub struct Settings {
    pub base_url: Option<String>,
    pub api_key: Option<String>,

    pub slskd: Option<SlskdSettings>,
    pub agent: Option<AgentSettings>,
}

pub struct SettingsContainer {
    folder: String,
    path: String,
    current: Settings,
}

impl SettingsContainer {
    pub fn new() -> Self {
        let folder = get_project_dirs()
            .config_dir()
            .to_str()
            .unwrap()
            .to_string();

        let path = format!("{}/settings.ron", folder.clone());
        let current =
            ron::from_str(&std::fs::read_to_string(&path).unwrap_or_else(|_| String::new()))
                .unwrap_or_else(|_| Settings::default());

        Self {
            folder,
            path,
            current,
        }
    }

    pub fn save(&self) {
        let _ = std::fs::create_dir_all(&self.folder)
            .inspect_err(|err| error!(?err, "Failed to create settings folder"))
            .and_then(|_| {
                std::fs::write(&self.path, &ron::to_string(&self.current).unwrap())
                    .inspect_err(|err| error!(?err, "Failed to write settings file"))
            });
    }
}

impl Deref for SettingsContainer {
    type Target = Settings;

    fn deref(&self) -> &Self::Target {
        &self.current
    }
}

impl DerefMut for SettingsContainer {
    fn deref_mut(&mut self) -> &mut Self::Target {
        &mut self.current
    }
}

pub fn get_project_dirs() -> ProjectDirs {
    ProjectDirs::from("net.pipe01.Dollop", "pipe01", "Dollop").unwrap()
}
