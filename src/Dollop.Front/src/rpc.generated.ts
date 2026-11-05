import { call } from "./rpc";
export type Connection = {
  id?: string;
  name: string;
}
export const ConnectionController = {
  getAvailableConnections(): Promise<Connection[]> {
    return call("ConnectionController", "GetAvailableConnections", []) as Promise<Connection[]>
  },
  pingURL(connectionID: string,url: string,): Promise<boolean> {
    return call("ConnectionController", "PingURL", [connectionID,url]) as Promise<boolean>
  },
  checkSavedAuth(): Promise<string> {
    return call("ConnectionController", "CheckSavedAuth", []) as Promise<string>
  },
  logIn(connectionID: string,baseUrl: string,username: string,password: string,): Promise<boolean> {
    return call("ConnectionController", "LogIn", [connectionID,baseUrl,username,password]) as Promise<boolean>
  },
  logOut(): Promise<void> {
    return call("ConnectionController", "LogOut", []) as Promise<void>
  },
}
export type Album = {
  libraryID: string;
  mbReleaseGroupID: string;
  title: string;
  artists: string[];
  year: number;
  totalSeconds: number;
  songCount: number;
}
export type Song = {
  libraryID: string;
  mbTrackID: string;
  title: string;
  artists: string[];
  albumID: string;
  duration: number;
}
export type Playlist = {
  libraryID: string;
  title: string;
  totalSeconds: number;
  songCount: number;
  overview?: string;
}
export type PageWithTotal_Album = {
  page: Album[];
  total: number;
}
export type PageWithTotal_Song = {
  page: Song[];
  total: number;
}
export type PageWithTotal_Playlist = {
  page: Playlist[];
  total: number;
}
export const LibraryController = {
  reload(abort?: AbortSignal): Promise<void> {
    return call("LibraryController", "Reload", [], abort) as Promise<void>
  },
  lookupAlbum(id: string,): Promise<Album> {
    return call("LibraryController", "LookupAlbum", [id]) as Promise<Album>
  },
  lookupSong(id: string,): Promise<Song> {
    return call("LibraryController", "LookupSong", [id]) as Promise<Song>
  },
  lookupPlaylist(id: string,): Promise<Playlist> {
    return call("LibraryController", "LookupPlaylist", [id]) as Promise<Playlist>
  },
  deletePlaylists(ids: string[],abort?: AbortSignal): Promise<void> {
    return call("LibraryController", "DeletePlaylists", [ids], abort) as Promise<void>
  },
  getAlbums(start: number,limit: number,): Promise<PageWithTotal_Album> {
    return call("LibraryController", "GetAlbums", [start,limit]) as Promise<PageWithTotal_Album>
  },
  getSongs(start: number,limit: number,): Promise<PageWithTotal_Song> {
    return call("LibraryController", "GetSongs", [start,limit]) as Promise<PageWithTotal_Song>
  },
  getPlaylists(start: number,limit: number,): Promise<PageWithTotal_Playlist> {
    return call("LibraryController", "GetPlaylists", [start,limit]) as Promise<PageWithTotal_Playlist>
  },
  getContainerSongs(containerID: string,abort?: AbortSignal): Promise<Song[]> {
    return call("LibraryController", "GetContainerSongs", [containerID], abort) as Promise<Song[]>
  },
}
export type RPCRequest = {
  requestID: number;
  controller: string;
  method: string;
  arguments: any[];
}
export type RPCResponse = {
  requestID: number;
  isError: boolean;
  data?: any;
}
export enum ClientMessageKind {
  Request = 0,
  Cancel = 1,
}
export enum ServerMessageKind {
  Response = 9,
  Event = 8,
}
