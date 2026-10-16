import mitt, { Emitter, Handler } from 'mitt';
import { onUnmounted } from 'vue';

export type Toast = {
    severity: "info" | "error";
    message: string;
    duration?: number;
}

type Events = {
    toast: Toast;
    reload: void;
};

export const emitter: Emitter<Events> = mitt<Events>();

export function useEmitterOn<Key extends keyof Events>(type: Key, handler: Handler<Events[Key]>) {
    emitter.on(type, handler);
    onUnmounted(() => emitter.off(type, handler));
}
