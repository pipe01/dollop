import { call } from "./rpc";
export const JellyfinController = {
  checkSavedAuth(): Promise<string> {
    return call("JellyfinController", "CheckSavedAuth", []) as Promise<string>
  },
  logIn(baseUrl: string,username: string,password: string,): Promise<boolean> {
    return call("JellyfinController", "LogIn", [baseUrl,username,password]) as Promise<boolean>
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
