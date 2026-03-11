using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CS2_Bridge.Models;

namespace CS2_Bridge;

public static class WebhookSender
{
    private static readonly HttpClient HttpClient = new();

    public static async Task SendEventAsync(string eventType, object eventData, CS2_BridgeConfig config)
    {
        try
        {
            if (config is null)
            {
                return;
            }

            if (!config.EnableWebhook)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(config.WebhookUrl))
            {
                if (config.LogWebhookFailure)
                {
                    Console.WriteLine($"[CS2_Bridge] Webhook URL is empty, skip sending event: {eventType}");
                }

                return;
            }

            var payload = new EventPayload
            {
                @event = eventType,
                data = eventData,
            };

            var json = JsonSerializer.Serialize(payload);

            using var request = new HttpRequestMessage(HttpMethod.Post, config.WebhookUrl)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            };

            request.Headers.Remove("X-Webhook-Secret");
            request.Headers.TryAddWithoutValidation("X-Webhook-Secret", config.WebhookSecret ?? string.Empty);

            var timeoutSeconds = config.WebhookTimeoutSeconds > 0 ? config.WebhookTimeoutSeconds : 5;
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));

            using var response = await HttpClient.SendAsync(request, timeoutCts.Token)
                .ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                if (config.LogWebhookSuccess)
                {
                    Console.WriteLine($"[CS2_Bridge] Webhook sent successfully: {eventType}");
                }
            }
            else if (config.LogWebhookFailure)
            {
                Console.WriteLine(
                    $"[CS2_Bridge] Webhook failed: {eventType}, status={(int)response.StatusCode} {response.StatusCode}"
                );
            }
        }
        catch (Exception exception)
        {
            if (config is not null && config.LogWebhookFailure)
            {
                Console.WriteLine($"[CS2_Bridge] Webhook exception: {eventType}, error={exception}");
            }
        }
    }
}
