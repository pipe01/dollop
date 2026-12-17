namespace Dollop.Plugins.Library.Fake;

/// <summary>
/// Makes plausible-looking names from word lists. A small share of names are "weird" (very long, non-Latin
/// scripts, emoji, punctuation) to shake out layout and sorting bugs.
/// </summary>
internal class NameGenerator(Random Rng, double WeirdChance)
{
    private static readonly string[] Adjectives =
    [
        "Electric", "Silent", "Golden", "Broken", "Velvet", "Neon", "Hollow", "Crimson", "Distant", "Paper",
        "Midnight", "Wild", "Frozen", "Lonely", "Burning", "Quiet", "Restless", "Glass", "Endless", "Faded",
        "Little", "Static", "Sweet", "Bitter", "Lucky", "Northern", "Sunday", "Secret", "Cosmic", "Tender",
    ];

    private static readonly string[] Nouns =
    [
        "Hearts", "Rivers", "Machines", "Wolves", "Gardens", "Echoes", "Satellites", "Ghosts", "Highways", "Mirrors",
        "Oceans", "Lanterns", "Engines", "Sparrows", "Horizons", "Shadows", "Cities", "Dreams", "Tides", "Signals",
        "Summer", "Motel", "Thunder", "Ashes", "Fever", "Static", "Parade", "Orchard", "Comet", "Harbor",
    ];

    private static readonly string[] Verbs =
    [
        "Running", "Falling", "Waiting", "Dancing", "Dreaming", "Drifting", "Calling", "Breaking", "Holding", "Leaving",
    ];

    private static readonly string[] FirstNames =
    [
        "Ada", "Milo", "June", "Theo", "Iris", "Otis", "Nina", "Felix", "Rosa", "Hugo", "Lena", "Arlo", "Mae", "Ezra", "Cleo",
    ];

    private static readonly string[] LastNames =
    [
        "Hart", "Vale", "Moreno", "Quinn", "Okafor", "Lindqvist", "Sato", "Reyes", "Novak", "Blackwood", "Ferreira", "Ashby",
    ];

    private static readonly string[] Weird =
    [
        "東京の夜明け", "Сибирский ветер", "سماء زرقاء", "बारिश की रात", "🔥🔥🔥", "Ünïcödé Ðrêäms", "…and then nothing",
        "A Song With An Absurdly Long Title That Keeps Going Well Past Where Any Reasonable Layout Would Expect It To End (Extended Remix)",
        "x", "\"Quotes\" & <Angles>", "   leading and trailing spaces   ", "ALL CAPS NO BREAKS ANYWHERE AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA",
        "1999", "$ign of the Tim€s", "Ǫ̵̛̟u̷̧͎i̶̬̓e̷͓͊t̸̰͘", "🎵 Emoji 🎶 In 🎸 Between 🥁",
    ];

    private T Pick<T>(T[] arr) => arr[Rng.Next(arr.Length)];
    private bool IsWeird() => Rng.NextDouble() < WeirdChance;

    public string ArtistName()
    {
        if (IsWeird()) return Pick(Weird);
        return Rng.Next(4) switch
        {
            0 => $"{Pick(FirstNames)} {Pick(LastNames)}",
            1 => $"The {Pick(Adjectives)} {Pick(Nouns)}",
            2 => $"{Pick(Nouns)} of {Pick(Nouns)}",
            _ => $"{Pick(Adjectives)}{Pick(Nouns).ToLowerInvariant()}",
        };
    }

    public string AlbumTitle()
    {
        if (IsWeird()) return Pick(Weird);
        return Rng.Next(5) switch
        {
            0 => $"{Pick(Adjectives)} {Pick(Nouns)}",
            1 => $"{Pick(Verbs)} {Pick(Nouns)}",
            2 => Pick(Nouns),
            3 => $"{Pick(Adjectives)} {Pick(Nouns)} (Deluxe Edition)",
            _ => $"Songs for {Pick(Adjectives)} {Pick(Nouns)}",
        };
    }

    public string SongTitle()
    {
        if (IsWeird()) return Pick(Weird);
        return Rng.Next(6) switch
        {
            0 => $"{Pick(Verbs)} {Pick(Nouns)}",
            1 => $"{Pick(Adjectives)} {Pick(Nouns)}",
            2 => $"{Pick(Verbs)} Through the {Pick(Nouns)}",
            3 => $"{Pick(Nouns)}",
            4 => $"{Pick(Adjectives)} {Pick(Nouns)} - Live",
            _ => $"When the {Pick(Nouns)} Are {Pick(Verbs)}",
        };
    }

    public string PlaylistTitle()
    {
        if (IsWeird()) return Pick(Weird);
        return Rng.Next(3) switch
        {
            0 => $"{Pick(Adjectives)} vibes",
            1 => $"{Pick(Nouns)} mix",
            _ => $"{Pick(Verbs).ToLowerInvariant()} at night",
        };
    }

    public string LyricLine()
    {
        if (IsWeird()) return Pick(Weird);
        return Rng.Next(5) switch
        {
            0 => $"{Pick(Verbs)} through the {Pick(Adjectives).ToLowerInvariant()} {Pick(Nouns).ToLowerInvariant()}",
            1 => $"Oh, {Pick(FirstNames)}, the {Pick(Nouns).ToLowerInvariant()} are {Pick(Verbs).ToLowerInvariant()}",
            2 => $"I was {Pick(Verbs).ToLowerInvariant()} with the {Pick(Nouns).ToLowerInvariant()}",
            3 => $"{Pick(Adjectives)} {Pick(Nouns).ToLowerInvariant()}, {Pick(Adjectives).ToLowerInvariant()} {Pick(Nouns).ToLowerInvariant()}",
            _ => $"And we keep on {Pick(Verbs).ToLowerInvariant()}",
        };
    }

    public string Sentence() => $"{Pick(Verbs)} songs for {Pick(Adjectives).ToLowerInvariant()} {Pick(Nouns).ToLowerInvariant()} and {Pick(Nouns).ToLowerInvariant()}.";
}
