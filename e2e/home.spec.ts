import { expect } from '@playwright/test';
import { test } from './fixtures';

test("setup shows with no saved auth", async ({ page, stub }) => {
  await stub({
    async checkSavedAuth() {
      return "https://example.com";
    },
    async libraryGetAlbums(_startIndex, _limit) {
        return [[], 0];
    },
    async playerGetState() {
        return {
            current_context: null,
            current_track: null,
            has_next: false,
            is_looping: false,
            load_state: 'None',
            playing: false,
            volume: 0.5,
        }
    },
  });

  await page.goto("/");

  await expect(page.getByRole('heading', { name: 'Your Library' })).toBeVisible();
});
