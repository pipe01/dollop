import type { Action, Album, Event, GlobalItemId, Playlist, PlaylistAction, Song, State } from "./types";
export function dummy(): Promise<Event> { if ((window as any).stub_dummy) {
    return (window as any).stub_dummy();
}
else
    throw "Called missing stub dummy"; }
export function checkSavedAuth(): Promise<string | null> { if ((window as any).stub_checkSavedAuth) {
    return (window as any).stub_checkSavedAuth();
}
else
    throw "Called missing stub checkSavedAuth"; }
export function logIn(baseUrl: string, username: string, password: string): Promise<void> { if ((window as any).stub_logIn) {
    return (window as any).stub_logIn(baseUrl, username, password);
}
else
    throw "Called missing stub logIn"; }
export function logOut(): Promise<void> { if ((window as any).stub_logOut) {
    return (window as any).stub_logOut();
}
else
    throw "Called missing stub logOut"; }
export function libraryClearCache(): Promise<void> { if ((window as any).stub_libraryClearCache) {
    return (window as any).stub_libraryClearCache();
}
else
    throw "Called missing stub libraryClearCache"; }
export function libraryGetAlbum(id: GlobalItemId): Promise<Album | null> { if ((window as any).stub_libraryGetAlbum) {
    return (window as any).stub_libraryGetAlbum(id);
}
else
    throw "Called missing stub libraryGetAlbum"; }
export function libraryGetAlbums(startIndex: number, limit: number): Promise<[
    Album[],
    number
]> { if ((window as any).stub_libraryGetAlbums) {
    return (window as any).stub_libraryGetAlbums(startIndex, limit);
}
else
    throw "Called missing stub libraryGetAlbums"; }
export function libraryGetPlaylist(id: GlobalItemId): Promise<Playlist | null> { if ((window as any).stub_libraryGetPlaylist) {
    return (window as any).stub_libraryGetPlaylist(id);
}
else
    throw "Called missing stub libraryGetPlaylist"; }
export function libraryGetPlaylists(startIndex: number, limit: number): Promise<[
    Playlist[],
    number
]> { if ((window as any).stub_libraryGetPlaylists) {
    return (window as any).stub_libraryGetPlaylists(startIndex, limit);
}
else
    throw "Called missing stub libraryGetPlaylists"; }
export function libraryGetSongs(albumId: GlobalItemId): Promise<Song[]> { if ((window as any).stub_libraryGetSongs) {
    return (window as any).stub_libraryGetSongs(albumId);
}
else
    throw "Called missing stub libraryGetSongs"; }
export function libraryDoPlaylistAction(playlistId: GlobalItemId, action: PlaylistAction): Promise<void> { if ((window as any).stub_libraryDoPlaylistAction) {
    return (window as any).stub_libraryDoPlaylistAction(playlistId, action);
}
else
    throw "Called missing stub libraryDoPlaylistAction"; }
export function librarySetItemImage(id: GlobalItemId, imageType: string, imagePath: string): Promise<void> { if ((window as any).stub_librarySetItemImage) {
    return (window as any).stub_librarySetItemImage(id, imageType, imagePath);
}
else
    throw "Called missing stub librarySetItemImage"; }
export function libraryEditPlaylist(id: GlobalItemId, title: string | null, overview: string | null): Promise<void> { if ((window as any).stub_libraryEditPlaylist) {
    return (window as any).stub_libraryEditPlaylist(id, title, overview);
}
else
    throw "Called missing stub libraryEditPlaylist"; }
export function libraryCreatePlaylist(title: string, itemIds: GlobalItemId[]): Promise<Playlist> { if ((window as any).stub_libraryCreatePlaylist) {
    return (window as any).stub_libraryCreatePlaylist(title, itemIds);
}
else
    throw "Called missing stub libraryCreatePlaylist"; }
export function libraryDeleteItems(itemIds: GlobalItemId[]): Promise<void> { if ((window as any).stub_libraryDeleteItems) {
    return (window as any).stub_libraryDeleteItems(itemIds);
}
else
    throw "Called missing stub libraryDeleteItems"; }
export function playerEnqueueSong(id: GlobalItemId): Promise<void> { if ((window as any).stub_playerEnqueueSong) {
    return (window as any).stub_playerEnqueueSong(id);
}
else
    throw "Called missing stub playerEnqueueSong"; }
export function playerSetContext(contextId: GlobalItemId, playIndex: number): Promise<void> { if ((window as any).stub_playerSetContext) {
    return (window as any).stub_playerSetContext(contextId, playIndex);
}
else
    throw "Called missing stub playerSetContext"; }
export function playerAction(action: Action): Promise<void> { if ((window as any).stub_playerAction) {
    return (window as any).stub_playerAction(action);
}
else
    throw "Called missing stub playerAction"; }
export function playerGetState(): Promise<State> { if ((window as any).stub_playerGetState) {
    return (window as any).stub_playerGetState();
}
else
    throw "Called missing stub playerGetState"; }
export function agentFetch(prompt: string): Promise<string> { if ((window as any).stub_agentFetch) {
    return (window as any).stub_agentFetch(prompt);
}
else
    throw "Called missing stub agentFetch"; }
export type Stubs = {
    dummy?: () => Promise<Event>;
    checkSavedAuth?: () => Promise<string | null>;
    logIn?: (baseUrl: string, username: string, password: string) => Promise<void>;
    logOut?: () => Promise<void>;
    libraryClearCache?: () => Promise<void>;
    libraryGetAlbum?: (id: GlobalItemId) => Promise<Album | null>;
    libraryGetAlbums?: (startIndex: number, limit: number) => Promise<[
        Album[],
        number
    ]>;
    libraryGetPlaylist?: (id: GlobalItemId) => Promise<Playlist | null>;
    libraryGetPlaylists?: (startIndex: number, limit: number) => Promise<[
        Playlist[],
        number
    ]>;
    libraryGetSongs?: (albumId: GlobalItemId) => Promise<Song[]>;
    libraryDoPlaylistAction?: (playlistId: GlobalItemId, action: PlaylistAction) => Promise<void>;
    librarySetItemImage?: (id: GlobalItemId, imageType: string, imagePath: string) => Promise<void>;
    libraryEditPlaylist?: (id: GlobalItemId, title: string | null, overview: string | null) => Promise<void>;
    libraryCreatePlaylist?: (title: string, itemIds: GlobalItemId[]) => Promise<Playlist>;
    libraryDeleteItems?: (itemIds: GlobalItemId[]) => Promise<void>;
    playerEnqueueSong?: (id: GlobalItemId) => Promise<void>;
    playerSetContext?: (contextId: GlobalItemId, playIndex: number) => Promise<void>;
    playerAction?: (action: Action) => Promise<void>;
    playerGetState?: () => Promise<State>;
    agentFetch?: (prompt: string) => Promise<string>;
};

