using System.Text.Json;
using System.Text.Json.Nodes;

namespace Dollop.Core;

public interface ISettingsFile
{
    JsonObject? GetSection(string name);
    void WriteSection<T>(string name, T value);
}

public class SettingsFile : ISettingsFile
{
    private static readonly string Path = DollopPaths.SettingsFile;

    private JsonNode? Current;

    public SettingsFile()
    {
        Current = ReadFromFile();
    }

    private static JsonObject ReadFromFile()
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);

        if (!File.Exists(Path))
            return [];

        return JsonNode.Parse(File.ReadAllText(Path)) as JsonObject ?? [];
    }

    public JsonObject? GetSection(string name)
    {
        return Current?[name] as JsonObject;
    }

    public void WriteSection<T>(string name, T value)
    {
        Current ??= new JsonObject();

        Current[name] = JsonSerializer.SerializeToNode(value);
        File.WriteAllText(Path, Current.ToJsonString());
    }
}

public interface ISettingsSection<T> where T : new()
{
    T Current { get; }

    void Update(Func<T, T> mutator);
}

public class SettingsSection<T>(ISettingsFile SettingsFile) : ISettingsSection<T> where T : new()
{
    private static readonly string SectionName = typeof(T).Name;

    public T Current { get; private set; } = SettingsFile.GetSection(SectionName).Deserialize<T>() ?? new T();

    public void Update(Func<T, T> mutator)
    {
        var newValue = mutator(Current);

        SettingsFile.WriteSection(SectionName, newValue);
    }
}
