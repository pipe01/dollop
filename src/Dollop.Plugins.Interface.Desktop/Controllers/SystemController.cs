using System.Diagnostics;
using Dollop.Plugins.Interface.Desktop.RPC;

namespace Dollop.Plugins.Interface.Desktop.Controllers;

public class SystemController : IController
{
    public void OpenUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Only http(s) URLs can be opened", nameof(url));

        Process.Start(new ProcessStartInfo(uri.ToString()) { UseShellExecute = true });
    }
}
