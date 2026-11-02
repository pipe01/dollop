using System.Text;
using System.Text.Json;

namespace Dollop.Core.Desktop.RPC;

public class TypeScriptGenerator(JsonSerializerOptions SerializerOptions)
{
    private readonly HashSet<Type> GeneratedTypes = [];
    private readonly StringBuilder Builder = new();

    public override string ToString() => Builder.ToString();

    public void Generate(Router.Controller controller)
    {
        var builder = new StringBuilder();

        builder.AppendLine($"export interface {controller.Name} {{");
        foreach (var method in controller.Methods)
        {
            Generate(method.Value, builder);
        }
        builder.AppendLine("}");

        Builder.Append(builder);
    }

    private void Generate(Router.ControllerMethod method, StringBuilder builder)
    {
        string returnType = GetTranslatedType(method.ReturnType);
        var name = SerializerOptions.PropertyNamingPolicy?.ConvertName(method.Name) ?? method.Name;

        builder.Append($"{name}(");
        foreach (var param in method.Parameters)
        {
            string type = GetTranslatedType(param.Type);

            builder.Append($"{param.Name}: {type},");
        }
        builder.AppendLine($"): {returnType};");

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
    };
    private string GetTranslatedType(Type type)
    {
        bool isAsync = false, isArray = false;

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
        {
            type = type.GetGenericArguments()[0];
            isAsync = true;
        }
        else if (type == typeof(Task))
        {
            type = typeof(void);
            isAsync = true;
        }

        if (type.IsArray)
        {
            type = type.GetElementType()!;
            isArray = true;
        }

        string retType;

        if (PredefinedTypes.TryGetValue(type, out var t))
        {
            retType = t;
        }
        else
        {
            GenerateObject(type);
            retType = type.Name;
        }

        if (isArray)
            retType += "[]";
        if (isAsync)
            retType = $"Promise<{retType}>";

        return retType;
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
            builder.AppendLine($"  {prop.Name}: {propType};");
        }

        builder.AppendLine("}");

        Builder.Append(builder);
    }
}
