using CounterStrikeSharp.API.Core;
using System.Text.Json.Serialization;

namespace CS2_Bridge
{
    public class CS2_BridgeConfig : BasePluginConfig
    {
        public override int Version { get; set; } = 1;

		// 是否启用向 bot 发送 webhook 功能
		[JsonPropertyName("enable_webhook")]
		public bool EnableWebhook { get; set; } = true;

		// bot 接收 webhook 的完整 URL（请替换为实际地址）
		[JsonPropertyName("webhook_url")]
		public string WebhookUrl { get; set; } = "http://localhost:xxxx/cs2/event";

		// 请求头 X-Webhook-Secret 的密钥，必须与 bot 配置一致
		[JsonPropertyName("webhook_secret")]
		public string WebhookSecret { get; set; } = "your-secret-key-here";

		// 单次 HTTP 请求超时时间（秒）
		[JsonPropertyName("webhook_timeout_seconds")]
		public int WebhookTimeoutSeconds { get; set; } = 5;

		// 发送成功时是否在服务器控制台打印日志
		[JsonPropertyName("log_webhook_success")]
		public bool LogWebhookSuccess { get; set; } = true;

		// 发送失败时是否打印错误日志（包含异常信息）
		[JsonPropertyName("log_webhook_failure")]
		public bool LogWebhookFailure { get; set; } = true;

    }
}
