using System.Text.Json;
using Dollop.Core.Services;
using Microsoft.Extensions.Logging;

namespace Dollop.Core.RPC;

public interface IRouter
{
    Task<string> Handle(string message);
}

public class Router(ILogger<Router> Logger, IEnumerable<IController> Controllers) : IRouter
{
    public async Task<string> Handle(string message)
    {
        var request = JsonSerializer.Deserialize<Request>(message);

        try
        {
            IController? controller = Controllers.FirstOrDefault(c => c.Name == request.Controller);
            if (controller == null)
            {
                return Response(request.RequestID, "Invalid controller", true);
            }

            var method = controller.GetType().GetMethod(request.Method);
            if (method == null)
            {
                return Response(request.RequestID, "Invalid method", true);
            }

            var args = method
                .GetParameters()
                .Zip(request.Arguments)
                .Select(p => JsonSerializer.Deserialize(p.Second, p.First.ParameterType))
                .ToArray();

            var returnValue = method.Invoke(controller, args);
            if (returnValue is Task t)
            {
                await t;
                returnValue = method.ReturnType.GetProperty(nameof(Task<>.Result))!.GetValue(returnValue);
            }

            return Response(request.RequestID, returnValue, false);
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Failed to handle request");

            return Response(request.RequestID, e.Message, true);
        }
    }

    private static string Response(int requestID, object? data, bool isError)
    {
        var response = new Response
        {
            RequestID = requestID,
            IsError = isError,
            Data = data,
        };
        var responseMessage = JsonSerializer.Serialize(response);

        return responseMessage;
    }
}
