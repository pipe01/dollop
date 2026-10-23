import { expect } from '@playwright/test';
import { test } from './fixtures';
import { Album } from '@/generated/types';
import range from 'lodash/range.js';
import { defaultStubs, randomAlbum } from './utils';

test("home shows using saved auth", async ({ page, stub }) => {
  await stub(defaultStubs);

  await page.goto("/");

  await expect(page.getByRole('heading', { name: 'Your Library' })).toBeVisible();
});

test("sidebar albums load when scrolling", async ({ page, stub, faker }) => {
  const perPage = 25;
  const albums: Album[] = range(perPage * 2 + 4).map(() => randomAlbum(faker));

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
