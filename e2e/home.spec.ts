import { expect } from '@playwright/test';
import { test } from './fixtures';
import { Stubs } from '@/generated/commands_stub';

import { Faker, en } from '@faker-js/faker';
import { Album } from '@/generated/types';
import range from 'lodash/range.js';

const faker = new Faker({ seed: 4, locale: [en] });

const defaultStubs: Stubs = {
  async checkSavedAuth() {
    return "https://invalid.url";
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
};

function randomAlbum(): Album {
  return {
    id: ["Album", faker.string.uuid()],
    artists: [faker.music.artist()],
    image_tag: null,
    song_count: 10,
    title: faker.music.album(),
    total_seconds: 1234,
    year: 2000,
  };
}

test("home shows using saved auth", async ({ page, stub }) => {
  await stub(defaultStubs);

  await page.goto("/");

  await expect(page.getByRole('heading', { name: 'Your Library' })).toBeVisible();
});

test("sidebar albums load when scrolling", async ({ page, stub }) => {
  const perPage = 25;
  const albums: Album[] = range(perPage * 2 + 4).map(randomAlbum);

  await stub({
    ...defaultStubs,
    async libraryGetAlbums(startIndex, limit) {
      if (limit != perPage)
        throw "Sidebar load count per page changed, please update the test";

      return [albums.slice(startIndex, startIndex + limit), albums.length];
    },
  });

  await page.goto("/");

  await page.getByRole('button', { name: 'Albums' }).click();

  await expect(page.getByTestId('sidebar-album')).toHaveCount(perPage);
  await expect(page.getByTestId('sidebar-album-placeholder')).toHaveCount(albums.length - perPage);

  await page.getByTestId("sidebar-album-placeholder").first().scrollIntoViewIfNeeded();

  await expect(page.getByTestId('sidebar-album')).toHaveCount(perPage * 2);
  await expect(page.getByTestId('sidebar-album-placeholder')).toHaveCount(albums.length - perPage * 2);

  await page.getByTestId("sidebar-album-placeholder").first().scrollIntoViewIfNeeded();

  await expect(page.getByTestId('sidebar-album')).toHaveCount(albums.length);
  await expect(page.getByTestId('sidebar-album-placeholder')).toHaveCount(0);
});
