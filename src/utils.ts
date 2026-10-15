import { Album } from "./generated/types";

export function formatDuration(seconds: number): string {
    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    const remainingSeconds = Math.floor(seconds % 60);

    if (hours > 0) {
        return `${hours} h ${minutes} min ${remainingSeconds.toFixed(0)} sec`;
    } else {
        return `${minutes} min ${remainingSeconds.toFixed(0)} sec`;
    }
}

export function formatDurationShort(seconds: number): string {
    const minutes = Math.floor(seconds / 60);
    const remainingSeconds = Math.floor(seconds % 60);

    return `${minutes}:${remainingSeconds.toString().padStart(2, '0')}`;
}

export function getAlbumArtUrl(baseUrl: string, album: Album) {
  return `${baseUrl}/Items/${album.id}/Images/Primary?tag=${album.image_tag}`;
}

