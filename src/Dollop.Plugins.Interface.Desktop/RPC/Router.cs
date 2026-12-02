using System.Reactive.Linq;
using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Dollop.Plugins.Interface.Desktop.RPC;

public interface IRouter
{
    event Action<string>? EventMessage;

    void Reset();

    void GenerateTypes(TypeScriptGenerator generator);

    Task<string?> Handle(string message);
}

public class Router : IRouter
{
    public readonly record struct Controller(string Name, IController Instance, Dictionary<string, ControllerMethod> Methods, EventInfo[] Events);
    public readonly record struct ControllerMethod(string Name, MethodInfo Method, MethodParameter[] Parameters,
        Type ReturnType, bool IsCancellable, Type? ObservableItemType);
    public readonly record struct MethodParameter(string Name, ParameterInfo Info, Type Type);

    public event Action<string>? EventMessage;

    private readonly ILogger<Router> Logger;
    private readonly Dictionary<string, Controller> Controllers;
    private readonly JsonSerializerOptions JsonSerializerOptions;

    private readonly Dictionary<int, CancellationTokenSource> RequestCancellations = [];

    private readonly Dictionary<int, IObservable<object?>> Observables = [];
    private readonly Dictionary<int, IDisposable> ObservableSubscriptions = [];
    private int ObservableCounter = 0;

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
                Methods = c.GetType()
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(m => !m.IsSpecialName)
                    .Concat(
                        c.GetType()
                            .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                            .SelectMany(p => new[] { p.GetMethod!, p.SetMethod! }.Where(m => m != null))
                    )
                    .ToDictionary(
                        m => m.Name,
                        m => new ControllerMethod
                        {
                            Name = m.Name,
                            Method = m,
                            Parameters = [..
                                m.GetParameters()
                                .Where(p => p.ParameterType != typeof(CancellationToken))
                                .Select(p => new MethodParameter(p.Name!, p, p.ParameterType))
                            ],
                            ReturnType = m.ReturnType,
                            IsCancellable = m.GetParameters().LastOrDefault()?.ParameterType == typeof(CancellationToken),
                            ObservableItemType =
                                m.ReturnType.IsGenericType && m.ReturnType.GetGenericTypeDefinition() == typeof(IObservable<>)
                                    ? m.ReturnType.GetGenericArguments()[0] : null
                        }
                ),
                Events = c.GetType().GetEvents(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly),
            }
        );

        foreach (var (name, controller) in Controllers)
        {
            foreach (var ev in controller.Events)
            {
                if (ev.EventHandlerType == typeof(Action))
                {
                    ev.AddEventHandler(controller.Instance, () => HandleEvent(null, controller.Name, ev.Name));
                }
                else if (ev.EventHandlerType!.IsGenericType && ev.EventHandlerType.GetGenericTypeDefinition() == typeof(Action<>))
                {
                    Action<object?> innerHandler = (o) => HandleEvent(o, controller.Name, ev.Name);

                    var resultType = ev.EventHandlerType!.GetGenericArguments()[0];

                    var getterType = typeof(GenericsHelper<>).MakeGenericType(resultType);
                    var handler = getterType.GetMethod(nameof(GenericsHelper<>.GetHandler))!.Invoke(null, [innerHandler]) as Delegate;

                    ev.AddEventHandler(controller.Instance, handler);
                }
                else
                {
                    throw new ArgumentException($"Unsupported event handler type: {ev.EventHandlerType}");
                }
            }
        }
    }

    public void Reset()
    {
        Logger.LogDebug("Resetting router");

        lock (RequestCancellations)
        {
            foreach (var item in RequestCancellations)
            {
                item.Value.Cancel();
            }
            RequestCancellations.Clear();
        }

        lock (Observables)
        {
            Observables.Clear();
        }

        lock (ObservableSubscriptions)
        {
            foreach (var item in ObservableSubscriptions)
            {
                item.Value.Dispose();
            }
            ObservableSubscriptions.Clear();
        }
    }

    public void GenerateTypes(TypeScriptGenerator generator)
    {
        foreach (var controller in Controllers)
        {
            generator.Generate(controller.Value);
        }

        generator.GenerateObject(typeof(RPCRequest));
        generator.GenerateObject(typeof(RPCResponse));
        generator.GenerateObject(typeof(ServerEvent));
        generator.GenerateObject(typeof(ObservableNotification));
        generator.GenerateEnum(typeof(ClientMessageKind));
        generator.GenerateEnum(typeof(ServerMessageKind));

        generator.GenerateControllersMap(Controllers.Values);
    }

    private void HandleEvent(object? data, string controller, string eventName)
    {
        var serverEvent = new ServerEvent(controller, eventName, data);
        var message = EncodeServerMessage(ServerMessageKind.Event, serverEvent);

        EventMessage?.Invoke(message);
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
                lock (RequestCancellations)
                {
                    if (RequestCancellations.TryGetValue(requestID, out var cts))
                        cts.Cancel();
                    else
                        Logger.LogDebug("Cancelled non-existing request {RequestID}", requestID);
                }
                return null;

            case ClientMessageKind.Subscribe:
                HandleSubscription(message[1..]);
                return null;

            case ClientMessageKind.Unsubscribe:
                int observableID = int.Parse(message[1..]);
                lock (ObservableSubscriptions)
                {
                    if (ObservableSubscriptions.TryGetValue(observableID, out var observable))
                    {
                        Logger.LogDebug("Unsubscribing from observable ID {ObservableID}", observableID);

                        ObservableSubscriptions.Remove(observableID);
                        observable.Dispose();
                    }
                    else
                    {
                        Logger.LogWarning("Unsubscribed from non-existing observable {ObservableID}", observableID);
                    }
                }
                return null;
        }

        throw new ArgumentException($"Invalid message type {messageType}");
    }

    private async Task<string> HandleRPCRequest(string message)
    {
        var request = JsonSerializer.Deserialize<RPCRequest>(message, JsonSerializerOptions);
        CancellationTokenSource? cts = null;

        if (Logger.IsEnabled(LogLevel.Trace))
            Logger.LogTrace("Calling controller {Controller} method {Method}", request.Controller, request.Method);

        try
        {
            if (!Controllers.TryGetValue(request.Controller, out var controller))
                return Response(request.RequestID, $"Invalid controller '{request.Controller}'", true);

            if (!controller.Methods.TryGetValue(request.Method, out var method))
                return Response(request.RequestID, $"Invalid method '{request.Method}'", true);

            if (method.Parameters.Length != request.Arguments.Length)
                return Response(request.RequestID, "Invalid argument count", true);

            var args = method.Parameters
                .Zip(request.Arguments)
                .Select(p => JsonSerializer.Deserialize(p.Second, p.First.Type, JsonSerializerOptions));

            if (method.IsCancellable)
            {
                cts = new();
                args = args.Append(cts.Token);

                lock (RequestCancellations)
                    RequestCancellations.Add(request.RequestID, cts);
            }

            object? returnValue = method.Method.Invoke(controller.Instance, [.. args]);
            if (returnValue is Task t)
            {
                await t;
                returnValue = method.ReturnType.GetProperty(nameof(Task<>.Result))?.GetValue(returnValue);
            }

            if (method.ObservableItemType != null)
            {
                if (returnValue == null)
                    return Response(request.RequestID, "Observable returned null", true);

                int observableID = Interlocked.Increment(ref ObservableCounter);
                IObservable<object?> observable = GenericsHelper.ToObjects(method.ObservableItemType, returnValue!);

                lock (Observables)
                    Observables.Add(observableID, observable);

                returnValue = observableID;

                Logger.LogDebug("RPC result is observable ID {ObservableID}", observableID);
            }

            return Response(request.RequestID, returnValue, false);
        }
        catch (TaskCanceledException) when (cts?.IsCancellationRequested == true)
        {
            Logger.LogWarning("Request was cancelled");

            return Response(request.RequestID, "Request was cancelled", true);
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Failed to handle request");

            return Response(request.RequestID, e.Message, true);
        }
        finally
        {
            if (cts != null)
            {
                lock (RequestCancellations)
                    RequestCancellations.Remove(request.RequestID);
            }
        }

        string Response(int requestID, object? data, bool isError)
        {
            var response = new RPCResponse(requestID, isError, data);
            return EncodeServerMessage(ServerMessageKind.Response, response);
        }
    }

    private void HandleSubscription(string message)
    {
        var observableID = int.Parse(message);

        IObservable<object?>? observable;
        lock (Observables)
        {
            if (!Observables.TryGetValue(observableID, out observable))
            {
                // TODO: send error
                Logger.LogWarning("Subscription to non-existing observable {ObservableID}", observableID);
                return;
            }
            Observables.Remove(observableID);
        }

        Logger.LogDebug("Subscribing to observable ID {ObservableID}", observableID);

        lock (ObservableSubscriptions)
        {
            var disposable = observable.Materialize().Subscribe(n =>
            {
                var notif = new ObservableNotification(observableID, n.Kind, n.HasValue ? n.Value : null);
                var message = EncodeServerMessage(ServerMessageKind.ObservableNotification, notif);

                EventMessage?.Invoke(message);
            });

            if (!ObservableSubscriptions.TryAdd(observableID, disposable))
            {
                disposable.Dispose();
                Logger.LogWarning("Observable with ID {ObservableID} is already subscribed", observableID);
            }
        }
    }

    private string EncodeServerMessage<T>(ServerMessageKind kind, T data)
    {
        var responseMessage = JsonSerializer.Serialize(data, JsonSerializerOptions);

        return (int)kind + responseMessage;
    }

    private class GenericsHelper<T>
    {
        public static Action<T> GetHandler(Action<object?> InnerHandler) => o => InnerHandler(o);

        public static IObservable<object?> ToObjects(IObservable<T> original) => original.Select(o => (object?)o);
    }

    private class GenericsHelper
    {
        public static Type Of(Type type) => typeof(GenericsHelper<>).MakeGenericType(type);

        public static IObservable<object?> ToObjects(Type itemType, object original)
        {
            return (IObservable<object?>)Of(itemType)
                .GetMethod(nameof(GenericsHelper<>.ToObjects))!
                .Invoke(null, [original])!;
        }
    }
}
