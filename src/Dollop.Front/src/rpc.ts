import type { Request, Response } from "./rpc.generated";

let requestCounter = 0;

const pendingCalls = new Map<number, (r: Response) => void>();

export class RPCError extends Error {
    constructor(message: string) {
        super(message);
        this.name = "RPCError";
    }
}

window.external.receiveMessage(msg => {
    const response = JSON.parse(msg) as Response;

    const handler = pendingCalls.get(response.requestID);
    if (handler) {
        pendingCalls.delete(response.requestID);

        handler(response);
    }
});

export async function call(controller: string, method: string, args: any[]): Promise<any> {
    const requestId = requestCounter++;

    const promise = new Promise<Response>(r => pendingCalls.set(requestId, r));

    window.external.sendMessage(JSON.stringify({
        requestID: requestId,
        controller,
        method,
        arguments: args,
    } satisfies Request));

    const response = await promise;

    if (response.isError)
        throw new RPCError(String(response.data));

    return response.data;
}

window.call = call;
