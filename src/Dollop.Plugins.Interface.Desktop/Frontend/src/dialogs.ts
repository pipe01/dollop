import { shallowRef, type Component } from "vue";

export type ConfirmOptions = {
  title: string;
  /** Plain text, or a component (e.g. `() => h("p", ...)`) for rich content. */
  body?: string | Component;
  confirmLabel?: string;
  cancelLabel?: string;
  /** Styles the confirm button as a destructive action. */
  danger?: boolean;
};

export type PendingConfirm = ConfirmOptions & { resolve: (confirmed: boolean) => void };

/** The confirmation currently shown by `<DialogHost />`, if any. */
export const pendingConfirm = shallowRef<PendingConfirm | null>(null);

/**
 * Shows a confirmation dialog and resolves to whether the user confirmed it.
 * Requires `<DialogHost />` to be mounted somewhere in the app.
 */
export function confirm(options: ConfirmOptions): Promise<boolean> {
  // Only one confirmation at a time: a new one cancels the previous one.
  pendingConfirm.value?.resolve(false);

  return new Promise((resolve) => {
    pendingConfirm.value = { ...options, resolve };
  });
}

export function settleConfirm(confirmed: boolean) {
  const pending = pendingConfirm.value;
  if (!pending) return;

  pendingConfirm.value = null;
  pending.resolve(confirmed);
}
