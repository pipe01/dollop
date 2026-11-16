using System.Text.Json.Nodes;

namespace Dollop.API;

public interface ISettingsFile
{
    JsonObject? GetSection(string name);
    void WriteSection<T>(string name, T value);
}

public interface ISettingsSection<T> where T : new()
{
    T Current { get; }

    void Update(Func<T, T> mutator);
}
