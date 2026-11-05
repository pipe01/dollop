import { ClientMessageKind, type RPCRequest, type RPCResponse } from "./rpc.generated";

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

export async function call(controller: string, method: string, args: any[], abort?: AbortSignal): Promise<any> {
    const requestId = requestCounter++;

    const promise = new Promise<RPCResponse>(r => pendingCalls.set(requestId, r));

    window.external.sendMessage(ClientMessageKind.Request + JSON.stringify({
        requestID: requestId,
        controller,
        method,
        arguments: args,
    } satisfies RPCRequest));

    const cancel = () => window.external.sendMessage(`${ClientMessageKind.Cancel}${requestId}`);
    abort?.addEventListener("abort", cancel, { once: true });

    const response = await promise;
    abort?.removeEventListener("abort", cancel);
    abort?.throwIfAborted();

    if (response.isError)
        throw new RPCError(String(response.data));

    return response.data;
}
