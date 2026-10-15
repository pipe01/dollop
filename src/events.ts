import mitt, { Emitter } from 'mitt';

export type Toast = {
    severity: "info" | "error";
    message: string;
    duration?: number;
}

type Events = {
    toast: Toast;
};

export const emitter: Emitter<Events> = mitt<Events>();
