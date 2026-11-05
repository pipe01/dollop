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
        if (method.IsCancellable)
            builder.Append("abort?: AbortSignal");
        builder.AppendLine($"): Promise<{returnType}> {{");

        var argNames = string.Join(',', method.Parameters.Select(p => p.Name));
        builder.AppendLine($"""    return call("{controller}", "{method.Name}", [{argNames}]{(method.IsCancellable ? ", abort" : "")}) as Promise<{returnType}>""");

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

            if (def == typeof(IEnumerable<>) || def == typeof(IReadOnlyList<>))
                return GetTranslatedType(type.GetGenericArguments()[0]) + "[]";
            if (def == typeof(Nullable<>))
                return ToNullable(GetTranslatedType(type.GetGenericArguments()[0]));
            if (def.FullName!.StartsWith("System.ValueTuple"))
                throw new Exception($"Tuples are not supported; on type {type}");
        }

        if (PredefinedTypes.TryGetValue(type, out var t))
            return t;

        if (type.IsEnum)
            return GenerateEnum(type);

        return GenerateObject(type);
    }

    public string GenerateObject(Type type)
    {
        string name = type.Name;
        if (type.IsGenericType)
            name = name.Replace("`" + type.GenericTypeArguments.Length, "") + "_" + string.Join("", type.GenericTypeArguments.Select(t => t.Name));

        if (GeneratedTypes.Contains(type))
            return name;
        GeneratedTypes.Add(type);

        var builder = new StringBuilder();
        var typeInfo = SerializerOptions.GetTypeInfo(type);

        builder.AppendLine($"export type {name} = {{");

        foreach (var prop in typeInfo.Properties)
        {
            string propType = GetTranslatedType(prop.PropertyType);

            builder.AppendLine($"  {prop.Name}{(prop.IsGetNullable ? "?" : "")}: {propType};");
        }

        builder.AppendLine("}");

        Builder.Append(builder);

        return name;
    }

    public string GenerateEnum(Type type)
    {
        if (GeneratedTypes.Contains(type))
            return type.Name;

        Builder.AppendLine($"export enum {type.Name} {{");

        foreach (var field in type.GetFields().Where(f => !f.IsSpecialName))
        {
            Builder.AppendLine($"  {field.Name} = {(int)field.GetValue(null)!},");
        }

        Builder.AppendLine("}");

        return type.Name;
    }

    private static string ToNullable(string type) => $"({type} | null | undefined)";
}
