using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Dollop.Desktop.RPC;

public interface IRouter
{
    void GenerateTypes(TypeScriptGenerator generator);


    Task<string?> Handle(string message);
}

public class Router : IRouter
{
    public readonly record struct Controller(string Name, IController Instance, Dictionary<string, ControllerMethod> Methods);
    public readonly record struct ControllerMethod(string Name, MethodInfo Method, MethodParameter[] Parameters, Type ReturnType, bool IsCancellable);
    public readonly record struct MethodParameter(string Name, Type Type);

    private readonly ILogger<Router> Logger;
    private readonly Dictionary<string, Controller> Controllers;
    private readonly JsonSerializerOptions JsonSerializerOptions;

    private readonly Dictionary<int, CancellationTokenSource> RequestCancellations = [];

    public Router(ILogger<Router> logger, IEnumerable<IController> controllers, JsonSerializerOptions serializerOptions)
    {
        this.Logger = logger;
        this.JsonSerializerOptions = serializerOptions;

        this.Controllers = controllers.ToDictionary(
            c => c.Name,
            c => new Controller
            {
                Name = c.Name,
                Instance = c,
                Methods = c.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).ToDictionary(
                    m => m.Name,
                    m => new ControllerMethod
                    {
                        Name = m.Name,
                        Method = m,
                        Parameters = [..
                            m.GetParameters()
                            .Where(p => p.ParameterType != typeof(CancellationToken))
                            .Select(p => new MethodParameter(p.Name!, p.ParameterType))
                        ],
                        ReturnType = m.ReturnType,
                        IsCancellable = m.GetParameters().LastOrDefault()?.ParameterType == typeof(CancellationToken),
                    }
                )
            }
        );
    }

    public void GenerateTypes(TypeScriptGenerator generator)
    {
        foreach (var controller in Controllers)
        {
            generator.Generate(controller.Value);
        }

        generator.GenerateObject(typeof(RPCRequest));
        generator.GenerateObject(typeof(RPCResponse));
        generator.GenerateEnum(typeof(ClientMessageKind));
        generator.GenerateEnum(typeof(ServerMessageKind));
    }

    public async Task<string?> Handle(string message)
    {
        var messageType = (ClientMessageKind)(message[0] - '0');

        switch (messageType)
        {
            case ClientMessageKind.Request:
                return await HandleRPCRequest(message[1..]);

            case ClientMessageKind.Cancel:
                int requestID = int.Parse(message[1..]);
                if (RequestCancellations.TryGetValue(requestID, out var cts))
                    cts.Cancel();
                else
                    Logger.LogDebug("Cancelled non-existing request {}", requestID);
                return null;
        }

        throw new ArgumentException($"Invalid message type {messageType}");
    }

    private async Task<string> HandleRPCRequest(string message)
    {
        var request = JsonSerializer.Deserialize<RPCRequest>(message, JsonSerializerOptions);
        CancellationTokenSource? cts = null;

        try
        {
            if (!Controllers.TryGetValue(request.Controller, out var controller))
                return Response(request.RequestID, "Invalid controller", true);

            if (!controller.Methods.TryGetValue(request.Method, out var method))
                return Response(request.RequestID, "Invalid method", true);

            if (method.Parameters.Length != request.Arguments.Length)
                return Response(request.RequestID, "Invalid argument count", true);

            var args = method.Parameters
                .Zip(request.Arguments)
                .Select(p => JsonSerializer.Deserialize(p.Second, p.First.Type, JsonSerializerOptions));

            if (method.IsCancellable)
            {
                cts = new();
                args = args.Append(cts.Token);

                RequestCancellations.Add(request.RequestID, cts);
            }

            object? returnValue = method.Method.Invoke(controller.Instance, [.. args]);
            if (returnValue is Task t)
            {
                await t;
                returnValue = method.ReturnType.GetProperty(nameof(Task<>.Result))?.GetValue(returnValue);
            }

            return Response(request.RequestID, returnValue, false);
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Failed to handle request");

            return Response(request.RequestID, e.Message, true);
        }
        finally
        {
            if (cts != null)
                RequestCancellations.Remove(request.RequestID);
        }

        string Response(int requestID, object? data, bool isError)
        {
            var response = new RPCResponse(requestID, isError, data);
            var responseMessage = JsonSerializer.Serialize(response, JsonSerializerOptions);

            return responseMessage;
        }
    }
}
