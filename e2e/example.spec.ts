import { test, expect, Page } from '@playwright/test';

import { Stubs } from "../src/generated/commands_stub"

function setStub<Key extends keyof Stubs>(page: Page, key: Key, fn: Stubs[Key]) {
  return page.exposeFunction("stub_" + key, fn!);
}

test("setup shows with no saved auth", async ({ page }) => {
  await setStub(page, "checkSavedAuth", async () => null);

  await page.goto("/");

  await expect(page.getByRole("heading", { name: "Welcome back" })).toBeVisible();
});
