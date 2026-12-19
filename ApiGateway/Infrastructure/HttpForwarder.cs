using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Http.Features;

namespace ApiGateway.Infrastructure;

// пересылает HTTP-запрос в выбранный сервис и возвращает клиенту его ответ
public class HttpForwarder(HttpClient client, ILogger<HttpForwarder> logger)
{
    // эти заголовки действуют только в пределах одного соединения
    private static readonly string[] HopByHopHeaders =
    [
        "Connection", "Keep-Alive", "Proxy-Authenticate", "Proxy-Authorization",
        "Proxy-Connection", "TE", "Trailer", "Transfer-Encoding", "Upgrade"
    ];

    public async Task ForwardAsync(HttpContext context, Uri destination)
    {
        // формируем новый запрос
        var request = context.Request;
        var cancellationToken = context.RequestAborted;
        var targetUri = new Uri(destination, request.GetEncodedPathAndQuery());

        using var outgoingRequest = new HttpRequestMessage(new HttpMethod(request.Method), targetUri);

        if (context.Features.Get<IHttpRequestBodyDetectionFeature>()?.CanHaveBody == true)
        {
            outgoingRequest.Content = new StreamContent(request.Body);
        }

        var excludedRequestHeaders = GetExcludedHeaders(
            request.Headers.Connection, request.Headers.ContainsKey("Transfer-Encoding"));
        // заголовок Host формирует HttpClient по адресу целевого сервиса
        excludedRequestHeaders.Add("Host");

        foreach (var header in request.Headers)
        {
            if (excludedRequestHeaders.Contains(header.Key))
                continue;

            if (!outgoingRequest.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()))
                outgoingRequest.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
        }

        // отправляем запрос к микросервису
        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(outgoingRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (HttpRequestException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "502 при отправке {Method} {Path} в {Service}",
                request.Method, request.Path, targetUri.Authority);
            context.Response.StatusCode = StatusCodes.Status502BadGateway;
            return;
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "504 при ожидании ответа на {Method} {Path} от {Service}",
                request.Method, request.Path, targetUri.Authority);
            context.Response.StatusCode = StatusCodes.Status504GatewayTimeout;
            return;
        }
        // отправляем ответ от микросервиса пользователю
        using (response)
        {
            context.Response.StatusCode = (int)response.StatusCode;
            var excludedResponseHeaders = GetExcludedHeaders(
                response.Headers.Connection, response.Headers.Contains("Transfer-Encoding"));

            foreach (var header in response.Headers.Concat(response.Content.Headers))
            {
                if (!excludedResponseHeaders.Contains(header.Key))
                    context.Response.Headers[header.Key] = header.Value.ToArray();
            }

            await response.Content.CopyToAsync(context.Response.Body, cancellationToken);
        }
    }

    private static HashSet<string> GetExcludedHeaders(
        IEnumerable<string?> connectionValues, bool hasTransferEncoding)
    {
        var excluded = new HashSet<string>(HopByHopHeaders, StringComparer.OrdinalIgnoreCase);
        // при наличии Transfer-Encoding пропускаем Content-Length, чтобы избежать двух способов задания длины тела
        if (hasTransferEncoding)
            excluded.Add("Content-Length");

        // заголовок Connection может перечислять дополнительные заголовки текущего соединения
        foreach (var value in connectionValues)
        {
            if (value is not null)
                excluded.UnionWith(value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }

        return excluded;
    }
}
