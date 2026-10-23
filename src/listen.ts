import { Event, listen as origListen } from "@tauri-apps/api/event";
import { Events } from "./generated/events";

export async function listen<Key extends keyof Events>(ev: Key, cb: (e: Event<Events[Key]>) => void) {
    if ((window as any).listen_stub) {
        (window as any).listen_stub(ev, cb);
    } else {
        await origListen<any>(ev, cb);
    }
}
