using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Lidarr.Http.ErrorManagement;
using Lidarr.Http.Extensions;
using Microsoft.AspNetCore.Http;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;

namespace Lidarr.Http.Middleware
{
    public class LoggingMiddleware
    {
        private static readonly Logger _loggerHttp = LogManager.GetLogger("Http");
        private static readonly Logger _loggerApi = LogManager.GetLogger("Api");
        private static int _requestSequenceID;

        private readonly LidarrErrorPipeline _errorHandler;
        private readonly RequestDelegate _next;
        private readonly IConfigFileProvider _config;

        public LoggingMiddleware(RequestDelegate next,
            LidarrErrorPipeline errorHandler,
            IConfigFileProvider config)
        {
            _next = next;
            _errorHandler = errorHandler;
            _config = config;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            LogStart(context);

            await _next(context);

            LogEnd(context);
        }

        private void LogStart(HttpContext context)
        {
            var id = Interlocked.Increment(ref _requestSequenceID);

            context.Items["ApiRequestSequenceID"] = id;
            context.Items["ApiRequestStartTime"] = DateTime.UtcNow;

            var reqPath = GetRequestPathAndQuery(context.Request);

            _loggerHttp.Trace("Req: {0} [{1}] {2} (from {3})", id, context.Request.Method, reqPath, GetOrigin(context));
        }

        private void LogEnd(HttpContext context)
        {
            var id = (int)context.Items["ApiRequestSequenceID"];
            var startTime = (DateTime)context.Items["ApiRequestStartTime"];

            var endTime = DateTime.UtcNow;
            var duration = endTime - startTime;

            var reqPath = GetRequestPathAndQuery(context.Request);

            _loggerHttp.Trace("Res: {0} [{1}] {2}: {3}.{4} ({5} ms)", id, context.Request.Method, reqPath, context.Response.StatusCode, (HttpStatusCode)context.Response.StatusCode, (int)duration.TotalMilliseconds);

            if (context.Request.IsApiRequest())
            {
                _loggerApi.Debug("[{0}] {1}: {2}.{3} ({4} ms)", context.Request.Method, reqPath, context.Response.StatusCode, (HttpStatusCode)context.Response.StatusCode, (int)duration.TotalMilliseconds);
            }
        }

        private string GetRequestPathAndQuery(HttpRequest request)
        {
            if (request.Path.Equals(_config.UrlBase + "/signin-oidc", StringComparison.OrdinalIgnoreCase) ||
                request.Path.Equals(_config.UrlBase + "/signout-callback-oidc", StringComparison.OrdinalIgnoreCase) ||
                request.Path.Equals("/signin-oidc", StringComparison.OrdinalIgnoreCase) ||
                request.Path.Equals("/signout-callback-oidc", StringComparison.OrdinalIgnoreCase))
            {
                return request.Path;
            }

            if (request.QueryString.Value.IsNotNullOrWhiteSpace() && request.QueryString.Value != "?")
            {
                return string.Concat(request.Path, request.QueryString);
            }
            else
            {
                return request.Path;
            }
        }

        private static string GetOrigin(HttpContext context)
        {
            if (context.Request.Headers["User-Agent"].ToString().IsNullOrWhiteSpace())
            {
                return context.GetRemoteIP();
            }
            else
            {
                return $"{context.GetRemoteIP()} {context.Request.Headers["User-Agent"]}";
            }
        }
    }
}
