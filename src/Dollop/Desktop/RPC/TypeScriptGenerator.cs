using System.Reflection;
using System.Text;
using System.Text.Json;

namespace Dollop.Desktop.RPC;

public class TypeScriptGenerator(JsonSerializerOptions SerializerOptions)
{
    private const string Prelude = """import { call } from "./rpc";""";

    private readonly HashSet<Type> GeneratedTypes = [];
    private readonly StringBuilder Builder = new(Prelude + "\n");

    public override string ToString() => Builder.ToString();

    public void Generate(Router.Controller controller)
    {
        var builder = new StringBuilder();

        builder.AppendLine($"export const {controller.Name} = {{");
        foreach (var method in controller.Methods)
        {
            Generate(method.Value, controller.Name, builder);
        }
        builder.AppendLine("}");

        Builder.Append(builder);
    }

    private void Generate(Router.ControllerMethod method, string controller, StringBuilder builder)
    {
        string returnType = GetTranslatedType(method.ReturnType);
        var name = SerializerOptions.PropertyNamingPolicy?.ConvertName(method.Name) ?? method.Name;

        builder.Append($"  {name}(");
        foreach (var param in method.Parameters)
        {
            string type = GetTranslatedType(param.Type);

            builder.Append($"{param.Name}: {type},");
        }
        builder.AppendLine($"): Promise<{returnType}> {{");

        var argNames = string.Join(',', method.Parameters.Select(p => p.Name));
        builder.AppendLine($"""    return call("{controller}", "{method.Name}", [{argNames}]) as Promise<{returnType}>""");

        builder.AppendLine("  },");
    }

    private static readonly Dictionary<Type, string> PredefinedTypes = new()
    {
        [typeof(void)] = "void",
        [typeof(object)] = "any",
        [typeof(JsonElement)] = "any",
        [typeof(string)] = "string",
        [typeof(byte)] = "number",
        [typeof(sbyte)] = "number",
        [typeof(short)] = "number",
        [typeof(ushort)] = "number",
        [typeof(int)] = "number",
        [typeof(uint)] = "number",
        [typeof(long)] = "number",
        [typeof(ulong)] = "number",
        [typeof(float)] = "number",
        [typeof(double)] = "number",
        [typeof(bool)] = "boolean",
        [typeof(Guid)] = "string",
    };
    private string GetTranslatedType(Type type)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
            type = type.GetGenericArguments()[0];
        else if (type == typeof(Task))
            type = typeof(void);

        if (type.IsArray)
            return GetTranslatedType(type.GetElementType()!) + "[]";

        if (type.IsGenericType)
        {
            var def = type.GetGenericTypeDefinition();

            if (def == typeof(IEnumerable<>))
                return GetTranslatedType(type.GetGenericArguments()[0]) + "[]";
            if (def == typeof(Nullable<>))
                return ToNullable(GetTranslatedType(type.GetGenericArguments()[0]));
            if (def.FullName!.StartsWith("System.ValueTuple"))
                return "[" + string.Join(",", type.GetGenericArguments().Select(GetTranslatedType)) + "]";
        }

        if (PredefinedTypes.TryGetValue(type, out var t))
            return t;

        GenerateObject(type);

        return type.Name;
    }

    public void GenerateObject(Type type)
    {
        if (GeneratedTypes.Contains(type))
            return;
        GeneratedTypes.Add(type);

        var builder = new StringBuilder();
        var typeInfo = SerializerOptions.GetTypeInfo(type);

        builder.AppendLine($"export type {type.Name} = {{");

        foreach (var prop in typeInfo.Properties)
        {
            string propType = GetTranslatedType(prop.PropertyType);

            builder.AppendLine($"  {prop.Name}{(prop.IsGetNullable ? "?" : "")}: {propType};");
        }

        builder.AppendLine("}");

        Builder.Append(builder);
    }

    private static string ToNullable(string type) => $"({type} | null | undefined)";
}
