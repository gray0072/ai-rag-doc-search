using System.Net;
using Microsoft.Extensions.Logging;

namespace DocSearch.AI.Providers;

/// <summary>
/// HTTP handler of one profile's client: an attempt timeout and retries of transient failures (NFR-3). Only failures where the
/// model did not start working are retried: connection errors and 429, 502, 503, 504, with exponential backoff and
/// jitter; a <c>Retry-After</c> header wins. Timeouts and 500 are not retried, as in FilmSearch: a local model that
/// timed out is most likely still generating (LM Studio keeps the request in its queue), so a second request would
/// double the load and the wait.
/// <para>
/// The lab needs no circuit breaker or fallback profile (FilmSearch's <c>AiHttpResilience</c>): a run that cannot reach
/// its model should stop, not answer with another model and spoil the measurement.
/// </para>
/// </summary>
internal sealed partial class TransientRetryHandler(
    ProviderOptions provider,
    string providerName,
    TimeSpan timeout,
    TimeProvider timeProvider,
    ILogger logger) : DelegatingHandler
{
    internal static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(30);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            attemptCts.CancelAfter(timeout);

            HttpResponseMessage response;
            try
            {
                response = await base.SendAsync(request, attemptCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException(
                    $"Provider '{providerName}' did not answer {request.RequestUri} within {timeout.TotalSeconds:0} s "
                    + "(AI:Providers:*:TimeoutSeconds, or the profile's TimeoutSeconds).", ex);
            }
            catch (HttpRequestException ex) when (attempt < provider.MaxRetries)
            {
                var delay = Backoff(attempt);
                LogRetry(logger, providerName, attempt + 1, provider.MaxRetries, ex.Message, delay.TotalMilliseconds);
                await Task.Delay(delay, timeProvider, cancellationToken).ConfigureAwait(false);
                continue;
            }

            if (attempt >= provider.MaxRetries || !IsTransient(response.StatusCode))
            {
                return response;
            }

            var wait = RetryAfter(response) ?? Backoff(attempt);
            LogRetry(logger, providerName, attempt + 1, provider.MaxRetries, $"HTTP {(int)response.StatusCode}", wait.TotalMilliseconds);
            response.Dispose();
            await Task.Delay(wait, timeProvider, cancellationToken).ConfigureAwait(false);
        }
    }

    internal static bool IsTransient(HttpStatusCode status) =>
        status is HttpStatusCode.TooManyRequests or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;

    private TimeSpan Backoff(int attempt)
    {
        var baseMs = provider.RetryDelayMs * Math.Pow(2, attempt);
        var jitter = 0.8 + (Random.Shared.NextDouble() * 0.4);
        return TimeSpan.FromMilliseconds(Math.Min(baseMs * jitter, MaxDelay.TotalMilliseconds));
    }

    private TimeSpan? RetryAfter(HttpResponseMessage response)
    {
        var header = response.Headers.RetryAfter;
        var delay = header?.Delta ?? (header?.Date is { } date ? date - timeProvider.GetUtcNow() : null);
        return delay is { } d ? TimeSpan.FromTicks(Math.Clamp(d.Ticks, 0, MaxDelay.Ticks)) : null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Provider {Provider}: retry {Attempt}/{MaxRetries} after {Reason}, waiting {DelayMs:0} ms")]
    private static partial void LogRetry(ILogger logger, string provider, int attempt, int maxRetries, string reason, double delayMs);
}
