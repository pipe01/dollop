import type { Emitter } from "mitt";
import { from, mergeMap, Observable, Subscriber } from "rxjs";
import { ClientMessageKind, Controllers, NotificationKind, ServerMessageKind, type ObservableNotification, type RPCRequest, type RPCResponse, type ServerEvent } from "./rpc.generated";

let requestCounter = 0;

const pendingCalls = new Map<number, (r: RPCResponse) => void>();
const subscriptions = new Map<number, Subscriber<any>>();

export class RPCError extends Error {
    constructor(message: string) {
        super(message);
        this.name = "RPCError";
    }
}

const asciiZero = "0".charCodeAt(0);

window.external.receiveMessage(msg => {
    const messageKind = (msg.charCodeAt(0) - asciiZero) as ServerMessageKind;

    switch (messageKind) {
        case ServerMessageKind.Response:
            const response = JSON.parse(msg.slice(1)) as RPCResponse;

            const handler = pendingCalls.get(response.requestID);
            if (handler) {
                pendingCalls.delete(response.requestID);

                handler(response);
            } else {
                console.warn(`Got response for unknown request ID ${response.requestID}`, response.data);
            }
            break;

        case ServerMessageKind.Event:
            const event = JSON.parse(msg.slice(1)) as ServerEvent;
            const controller = Controllers[event.controller as keyof typeof Controllers];

            if ("events" in controller)
                (controller.events as Emitter<any>).emit(event.event, event.data);
            break;

        case ServerMessageKind.ObservableNotification:
            const notif = JSON.parse(msg.slice(1)) as ObservableNotification;

            console.log(notif);

            const subscriber = subscriptions.get(notif.subscriptionID);
            if (subscriber) {
                switch (notif.kind) {
                    case NotificationKind.OnNext:
                        subscriber.next(notif.data);
                        break;
                    case NotificationKind.OnCompleted:
                        subscriber.complete();
                        break;
                    case NotificationKind.OnError:
                        subscriber.error(notif.data);
                        break;
                }
            } else {
                console.warn(`Got observable notification for unknown subscription ID ${notif.subscriptionID}`, notif.data);
            }
            break;
    }
});

function sendMessage(kind: ClientMessageKind, data: any) {
    window.external.sendMessage(kind + JSON.stringify(data));
}

export async function call<T>(controller: string, method: string, args: any[], abort?: AbortSignal): Promise<T> {
    const requestId = requestCounter++;

    const promise = new Promise<RPCResponse>(r => pendingCalls.set(requestId, r));

    sendMessage(ClientMessageKind.Request, {
        requestID: requestId,
        controller,
        method,
        arguments: args,
    } satisfies RPCRequest);

    const cancel = () => window.external.sendMessage(`${ClientMessageKind.Cancel}${requestId}`);
    abort?.addEventListener("abort", cancel, { once: true });

    const response = await promise;
    abort?.removeEventListener("abort", cancel);
    abort?.throwIfAborted();

    if (response.isError)
        throw new RPCError(String(response.data));

    return response.data;
}

export function getObservable<T>(controller: string, method: string, args: any[]): Observable<T> {
    let subscribed = false;

    const callObservable = from(call<number>(controller, method, args));

    return callObservable.pipe(
        mergeMap(observableID => new Observable<T>(subscription => {
            if (subscribed)
                throw new Error("Observable can only be subscribed to once");
            subscribed = true;

            subscriptions.set(observableID, subscription);

            sendMessage(ClientMessageKind.Subscribe, observableID);

            subscription.add(() => sendMessage(ClientMessageKind.Unsubscribe, observableID));
        }))
    );
}
