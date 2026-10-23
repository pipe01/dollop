import { Stubs } from "@/generated/commands_stub";
import { Album } from "@/generated/types";
import { Faker } from "@faker-js/faker";

export const defaultStubs: Stubs = {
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

export function randomAlbum(faker: Faker): Album {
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
