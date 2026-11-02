import type { RPCRequest, RPCResponse } from "./rpc.generated";

let requestCounter = 0;

const pendingCalls = new Map<number, (r: RPCResponse) => void>();

export class RPCError extends Error {
    constructor(message: string) {
        super(message);
        this.name = "RPCError";
    }
}

window.external.receiveMessage(msg => {
    const response = JSON.parse(msg) as RPCResponse;

    const handler = pendingCalls.get(response.requestID);
    if (handler) {
        pendingCalls.delete(response.requestID);

        handler(response);
    } else {
        console.warn(`Got response for unknown request ID ${response.requestID}`);
    }
});

export async function call(controller: string, method: string, args: any[]): Promise<any> {
    const requestId = requestCounter++;

    const promise = new Promise<RPCResponse>(r => pendingCalls.set(requestId, r));

    window.external.sendMessage(JSON.stringify({
        requestID: requestId,
        controller,
        method,
        arguments: args,
    } satisfies RPCRequest));

    const response = await promise;

    if (response.isError)
        throw new RPCError(String(response.data));

    return response.data;
}
