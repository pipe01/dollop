import { call } from "./rpc";
export type Connection = {
  id: string;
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
}
export const LibraryController = {
  refresh(): Promise<void> {
    return call("LibraryController", "Refresh", []) as Promise<void>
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
  data: any;
}
