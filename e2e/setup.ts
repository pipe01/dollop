import { expect } from '@playwright/test';
import { test } from './fixtures';

test("setup shows with no saved auth", async ({ page, stub }) => {
  await stub({
    async checkSavedAuth() {
      return null;
    }
  });

  await page.goto("/");

  await expect(page.getByRole("heading", { name: "Welcome back" })).toBeVisible();
});

test("setup checks connection", async ({ page, stub }) => {
  await stub({
    async checkSavedAuth() {
      return null;
    }
  });

  await page.goto("/");

  await page.route("https://example.com/System/Ping", async route => {
    await route.fulfill({ json: "Jellyfin Server" });
  });

  await page.getByRole('textbox', { name: 'Base URL' }).fill("https://example.com");

  await expect(page.getByTitle("Found valid server")).toBeVisible();
});
