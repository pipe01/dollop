import { Stubs } from '@/generated/commands_stub';
import { en, Faker } from '@faker-js/faker';

import { test as base, Disposable, expect } from '@playwright/test';

export interface Stubbed extends Disposable {
    fire: (ev: string, data: any) => void;
}
export type Stubber = (s: Stubs) => Promise<Stubbed>;

type Fixtures = {
    stub: Stubber,
    faker: Faker,
}

export const test = base.extend<Fixtures>({
    async stub({ page }, use) {
        await use(async stubs => {
            const disposables = await Promise.all(
                Object.entries(stubs)
                    .filter(e => e[1] != undefined)
                    .map(([name, fn]) => page.exposeFunction("stub_" + name, fn))
            );

            const subscriptions = new Map<string, Function[]>();
            disposables.push(await page.exposeFunction("listen_stub", (ev: string, cb: Function) => {
                let subs = subscriptions.get(ev);
                if (!subs) {
                    subs = [];
                    subscriptions.set(ev, subs);
                }
                subs.push(cb);
            }));

            const dispose = async () => { await Promise.all(disposables.map(d => d.dispose())) };

            return {
                dispose,
                [Symbol.asyncDispose]: dispose,
                fire(ev, data) {
                    subscriptions.get(ev)?.forEach(c => c(data));
                },
            }
        })
    },
    async faker({}, use) {
        await use(new Faker({ seed: 4, locale: [en] }));
    }
});
export { expect };
