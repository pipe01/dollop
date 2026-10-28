use std::{
    fs::{self, File},
    io::{self, BufReader, Read, Seek, Write},
    path::PathBuf,
};

use stream_download::{StreamDownload, storage::StorageProvider};
use tracing::debug;

use crate::settings;

#[derive(Clone)]
pub struct CacheKey {
    pub song_id: String,
}

impl CacheKey {
    fn hash(&self) -> String {
        blake3::hash(self.song_id.as_bytes()).to_hex().to_string()
    }
}

pub struct CachedStorage {
    base: PathBuf,
}

impl CachedStorage {
    pub fn new() -> Self {
        Self {
            base: settings::get_project_dirs().cache_dir().join("media"),
        }
    }

    fn cached_path(&self, key: CacheKey) -> PathBuf {
        self.base.join(key.hash())
    }

    pub fn get_cached(&self, key: CacheKey) -> Option<File> {
        File::open(self.cached_path(key)).ok()
    }

    pub fn get_storage_provider(&self, key: CacheKey) -> CachedStorageProvider {
        let final_path = self.cached_path(key);

        CachedStorageProvider {
            final_path: final_path.clone(),
            part_path: final_path.with_extension("part"),
        }
    }
}

#[derive(Clone)]
pub struct CachedStorageProvider {
    final_path: PathBuf,
    part_path: PathBuf,
}

impl CachedStorageProvider {
    pub fn commit(&mut self) -> io::Result<()> {
        debug!(path = ?self.part_path, "Commit cached song");

        fs::rename(self.part_path.clone(), self.final_path.clone())?;

        Ok(())
    }
}

impl StorageProvider for CachedStorageProvider {
    type Reader = FileReader;
    type Writer = FileWriter;

    fn into_reader_writer(
        self,
        _content_length: Option<u64>,
    ) -> std::io::Result<(Self::Reader, Self::Writer)> {
        debug!(path = ?self.part_path, "Creating cached storage file");

        fs::create_dir_all(self.part_path.parent().unwrap())?;

        let writer = File::options()
            .write(true)
            .create(true)
            .truncate(true)
            .open(&self.part_path)?;
        let reader = File::open(&self.part_path)?;

        let reader = FileReader(BufReader::new(reader));

        Ok((reader, FileWriter(writer, self.part_path)))
    }
}

pub struct FileReader(BufReader<File>);

impl Read for FileReader {
    fn read(&mut self, buf: &mut [u8]) -> io::Result<usize> {
        self.0.read(buf)
    }
}

impl Seek for FileReader {
    fn seek(&mut self, position: io::SeekFrom) -> io::Result<u64> {
        self.0.seek(position)
    }
}

pub struct FileWriter(File, PathBuf);

impl Write for FileWriter {
    fn write(&mut self, buf: &[u8]) -> io::Result<usize> {
        self.0.write(buf)
    }

    fn flush(&mut self) -> io::Result<()> {
        self.0.flush()
    }
}

impl Seek for FileWriter {
    fn seek(&mut self, pos: io::SeekFrom) -> io::Result<u64> {
        self.0.seek(pos)
    }
}

impl Drop for FileWriter {
    fn drop(&mut self) {
        // We remove the .part file. If the download has already completed by this point,
        // the file will have been renamed and the .part path doesn't exist, which will fail.
        let _ = fs::remove_file(&self.1);
    }
}

pub enum CachedOrStream {
    Cached(File),
    Stream(StreamDownload<CachedStorageProvider>),
}

impl Read for CachedOrStream {
    fn read(&mut self, buf: &mut [u8]) -> io::Result<usize> {
        match self {
            Self::Cached(v) => v.read(buf),
            Self::Stream(v) => v.read(buf),
        }
    }
}

impl Seek for CachedOrStream {
    fn seek(&mut self, pos: io::SeekFrom) -> io::Result<u64> {
        match self {
            Self::Cached(v) => v.seek(pos),
            Self::Stream(v) => v.seek(pos),
        }
    }
}
