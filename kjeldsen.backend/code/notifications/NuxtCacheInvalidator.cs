using System.Text;
using System.Text.Json;
using kjeldsen.backend.code.services.Background;
using kjeldsen.backend.code.settings;
using Microsoft.Extensions.Options;

namespace kjeldsen.backend.code.notifications;

/// <summary>
/// The one call to the frontend's purge endpoint, shared by the publish and unpublish handlers.
/// The URL and header are the ones the frontend has always accepted; it is the frontend's own
/// cache behind them that changed between V1 and V2.
/// </summary>
public sealed class NuxtCacheInvalidator
{
    private readonly string _host;
    private readonly string _apiKey;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IBackgroundTaskQueue _taskQueue;
    private readonly ILogger<NuxtCacheInvalidator> _logger;

    public NuxtCacheInvalidator(
        IOptions<NuxtSettings> settings,
        IHttpClientFactory httpClientFactory,
        IBackgroundTaskQueue taskQueue,
        ILogger<NuxtCacheInvalidator> logger)
    {
        _host = settings.Value.Host.TrimEnd('/');
        _apiKey = settings.Value.ApiKey;
        _httpClientFactory = httpClientFactory;
        _taskQueue = taskQueue;
        _logger = logger;
    }

    /// <summary>
    /// Fire-and-forget: the editor's action must not wait on the frontend answering, and it must
    /// work outside a web request too (a uSync startup import publishes without one).
    /// </summary>
    public void Queue(IEnumerable<string> cacheKeys)
    {
        var tags = cacheKeys.ToHashSet().ToArray();
        if (tags.Length == 0) return;

        _taskQueue.QueueBackgroundWorkItem(cancellationToken => InvalidateAsync(tags, cancellationToken));
    }

    private async Task InvalidateAsync(string[] tags, CancellationToken cancellationToken)
    {
        using var request = new StringContent(JsonSerializer.Serialize(tags), Encoding.UTF8, "application/json");
        request.Headers.Add("x-nuxt-multi-cache-token", _apiKey);

        try
        {
            var client = _httpClientFactory.CreateClient();
            using var response = await client.PostAsync($"{_host}/__nuxt_multi_cache/purge/tags", request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Nuxt cache invalidation failed: {StatusCode} - {Reason}", response.StatusCode, response.ReasonPhrase);
            }
            else
            {
                _logger.LogInformation("Nuxt cache invalidation triggered for tags: {Tags}", string.Join(", ", tags));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Nuxt cache invalidation endpoint");
        }
    }
}
