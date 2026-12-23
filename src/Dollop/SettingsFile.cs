using System.Text.Json;
using System.Text.Json.Nodes;
using Dollop.API;

namespace Dollop;

class SettingsFile : ISettingsFile
{
    private static readonly string Path = DollopPaths.Instance.SettingsFile;
    private static readonly JsonSerializerOptions SerializingOptions = new()
    {
        WriteIndented = true,
    };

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
        File.WriteAllText(Path, Current.ToJsonString(SerializingOptions));
    }
}

public class SettingsSection<T>(ISettingsFile SettingsFile) : ISettingsSection<T> where T : new()
{
    private static readonly string SectionName = GetSectionName();
    private static string GetSectionName()
    {
        var t = typeof(T);

        string name;
        if (t.IsAssignableTo(typeof(ISettingsObject)))
            name = (string)t.GetProperty(nameof(ISettingsObject.SectionName))!.GetValue(null)!;
        else
            name = t.Name;

        if (t.Assembly == typeof(Program).Assembly)
            return name;
        return t.Assembly.GetName().Name + "::" + name;
    }

    public event Action<T>? Updated;

    public T Current { get; private set; } = SettingsFile.GetSection(SectionName).Deserialize<T>() ?? new T();

    public void Update(Func<T, T> mutator)
    {
        var newValue = mutator(Current);

        SettingsFile.WriteSection(SectionName, newValue);

        Updated?.Invoke(newValue);
    }
}
