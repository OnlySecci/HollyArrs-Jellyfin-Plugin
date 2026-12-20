using System.Text;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.HolyArrs;

public sealed class Registration : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection services, IServerApplicationHost host)
        => services.AddSingleton<IStartupFilter, WebIntegration>();
}

// Only buffer the Jellyfin Web entry document. Never edit files in the image.
public sealed class WebIntegration : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, proceed) =>
        {
            var request = context.Request;
            var path = request.Path.Value ?? "";
            if (!HttpMethods.IsGet(request.Method)
                || !(path.EndsWith("/web/index.html", StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith("/web/", StringComparison.OrdinalIgnoreCase)))
            {
                await proceed();
                return;
            }

            request.Headers.Remove("Accept-Encoding");
            request.Headers.Remove("If-None-Match");
            request.Headers.Remove("If-Modified-Since");
            request.Headers.Remove("Range");
            var response = context.Response;
            var stream = response.Body;
            using var buffer = new MemoryStream();
            response.Body = buffer;
            try { await proceed(); }
            finally { response.Body = stream; }

            if (!response.HasStarted && response.StatusCode == 200
                && response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true
                && !response.Headers.ContainsKey("Content-Encoding"))
            {
                var html = Encoding.UTF8.GetString(buffer.ToArray());
                var end = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
                if (end >= 0 && !html.Contains("HolyArrs/client.js", StringComparison.Ordinal))
                {
                    var bytes = Encoding.UTF8.GetBytes(html.Insert(end, "<script defer src=\"../HolyArrs/client.js\"></script>"));
                    response.Headers.Remove("ETag");
                    response.Headers.Remove("Last-Modified");
                    response.Headers.CacheControl = "no-store";
                    response.ContentLength = bytes.Length;
                    await stream.WriteAsync(bytes, context.RequestAborted);
                    return;
                }
            }
            buffer.Position = 0;
            await buffer.CopyToAsync(stream, context.RequestAborted);
        });
        next(app);
    };
}
