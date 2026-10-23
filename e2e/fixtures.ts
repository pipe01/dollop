import { Stubs } from '@/generated/commands_stub';

import { test as base, Disposable, expect } from '@playwright/test';

export type Stubber = (s: Stubs) => Promise<Disposable>;

export const test = base.extend<{ stub: Stubber }>({
    stub: async ({ page }, use) => {
        await use(async stubs => {
            const disposables = await Promise.all(
                Object.entries(stubs)
                    .filter(e => e[1] != undefined)
                    .map(([name, fn]) => page.exposeFunction("stub_" + name, fn))
            )

            const dispose = async () => { await Promise.all(disposables.map(d => d.dispose())) };

            return {
                dispose,
                [Symbol.asyncDispose]: dispose,
            }
        })
    }
});
export { expect };
