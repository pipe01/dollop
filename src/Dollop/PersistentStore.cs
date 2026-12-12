using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Dollop.API;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Dollop;

public class PersistentStore : IPersistentStore
{
    private readonly Lock Lock = new();
    private readonly ILogger Logger;

    private readonly Dictionary<Guid, object?> Cache = [];
    private readonly Dictionary<Guid, JsonElement> Disk;

    private static string FilePath => Path.Combine(DollopPaths.Instance.CacheDir, "state.json");

    // Debounce delay for flushing Writes to disk
    private static readonly TimeSpan SaveDelay = TimeSpan.FromSeconds(5);
    private readonly Timer SaveTimer;

    public PersistentStore(IHostApplicationLifetime lifetime, ILogger<PersistentStore> logger)
    {
        Logger = logger;
        Disk = ReadFromDisk();
        SaveTimer = new(_ => SaveToDisk());

        lifetime.ApplicationStopped.Register(() =>
        {
            SaveTimer.Dispose();
            SaveToDisk();
        });
    }

    private Dictionary<Guid, JsonElement> ReadFromDisk()
    {
        Logger.LogDebug("Reading persisted state from disk");

        try
        {
            using var stream = File.Open(FilePath, FileMode.Open);

            return JsonSerializer.Deserialize<Dictionary<Guid, JsonElement>>(stream) ?? [];
        }
        catch (FileNotFoundException)
        {
            Logger.LogDebug("No store file found");
        }
        catch (Exception e)
        {
            Logger.LogWarning(e, "Failed to read persisted state from disk");
        }

        return [];
    }

    public void Write<T>(Guid key, T value)
    {
        lock (Lock)
            Cache[key] = value;

        try
        {
            SaveTimer.Change(SaveDelay, Timeout.InfiniteTimeSpan);
        }
        catch (ObjectDisposedException)
        {
            // Already shutting down
        }
    }

    public bool TryRead<T>(Guid key, [MaybeNullWhen(false)] out T value)
    {
        lock (Lock)
        {
            if (Cache.TryGetValue(key, out var obj) && obj is T t)
            {
                value = t;
                return true;
            }
            else if (Disk.TryGetValue(key, out var json) && json.ValueKind != JsonValueKind.Null)
            {
                try
                {
                    value = json.Deserialize<T>()!;
                    return true;
                }
                catch (Exception e)
                {
                    Logger.LogWarning(e, "Failed to deserialize persisted state for key {Key}", key);
                }
            }

            value = default;
            return false;
        }
    }

    private void SaveToDisk()
    {
        Logger.LogDebug("Writing persistent state to disk");

        lock (Lock)
        {
            try
            {
                // Atomic file write

                var tempPath = FilePath + ".tmp";
                using (var stream = File.Open(tempPath, FileMode.Create))
                    JsonSerializer.Serialize(stream, Cache);

                File.Move(tempPath, FilePath, overwrite: true);

                Logger.LogDebug("Wrote persistent state to disk");
            }
            catch (Exception e)
            {
                Logger.LogWarning(e, "Failed to write persisted state to disk");
            }
        }
    }
}
