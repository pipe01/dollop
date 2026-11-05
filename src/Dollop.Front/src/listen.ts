import { type Event as TauriEvent, listen as origListen } from "@tauri-apps/api/event";
import type { Events } from "./generated/events";
import type { Event } from "./generated/types";

async function listenTauri<Key extends keyof Events>(ev: Key, cb: (e: TauriEvent<Events[Key]>) => void) {
  if ((window as any).listen_stub) {
    (window as any).listen_stub(ev, cb);
  } else {
    await origListen<any>(ev, cb);
  }
}

type EventNames<T> = T extends string ? T : keyof T;
type EventName = EventNames<Event>;

type PayloadOf<K extends EventName> = Extract<
  Event,
  { [P in K]: unknown } | K
> extends { [P in K]: infer V } ? V : never;

export async function listen<E extends EventName>(event: E, cb: (data: PayloadOf<E>) => void) {
  // await listenTauri("event", e => {
  //   if ((typeof e.payload === "string" && e.payload == event) || event in (e.payload as any)) {
  //     cb(typeof e.payload === "string" ? undefined : (e.payload as any)[event]);
  //   }
  // });
}
