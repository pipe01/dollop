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
  playlistItemID?: string;
}
export type Playlist = {
  libraryID: string;
  title: string;
  totalSeconds: number;
  songCount: number;
  overview?: string;
}
export const LibraryController = {
  refresh(): Promise<void> {
    return call("LibraryController", "Refresh", []) as Promise<void>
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
  deletePlaylists(ids: string[],): Promise<void> {
    return call("LibraryController", "DeletePlaylists", [ids]) as Promise<void>
  },
  getAlbums(start: number,limit: number,): Promise<[Album[],number]> {
    return call("LibraryController", "GetAlbums", [start,limit]) as Promise<[Album[],number]>
  },
  getSongs(start: number,limit: number,): Promise<[Song[],number]> {
    return call("LibraryController", "GetSongs", [start,limit]) as Promise<[Song[],number]>
  },
  getPlaylists(start: number,limit: number,): Promise<[Playlist[],number]> {
    return call("LibraryController", "GetPlaylists", [start,limit]) as Promise<[Playlist[],number]>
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
