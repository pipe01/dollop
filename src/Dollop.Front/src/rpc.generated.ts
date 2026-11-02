export interface JellyfinController {
logIn(username: string,password: string,): Promise<void>;
}
export type Request = {
  requestID: number;
  controller: string;
  method: string;
  arguments: any[];
}
export type Response = {
  requestID: number;
  isError: boolean;
  data: any;
}

