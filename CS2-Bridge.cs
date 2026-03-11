using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Core.Attributes;
using CounterStrikeSharp.API.Core.Attributes.Registration;
using CounterStrikeSharp.API.Modules.Commands;
using CS2_Bridge.Models;

namespace CS2_Bridge;

// [MinimumApiVersion(160)]
public class CS2_Bridge : BasePlugin, IPluginConfig<CS2_BridgeConfig>
{
    private string? _lastMapName;
    private bool _lastWebhookSendSucceeded;
    private DateTime? _lastWebhookSendAt;

    public override string ModuleName => "CS2-Bridge";
    public override string ModuleDescription => "A CS2 server plugin for webhook integration";
    public override string ModuleAuthor => "Akiyy";
    public override string ModuleVersion => "0.0.1";

    public CS2_BridgeConfig Config { get; set; } = new();

    public void OnConfigParsed(CS2_BridgeConfig config)
	{
        Console.WriteLine($"WebhookEnabled={config.EnableWebhook}, Url={config.WebhookUrl}");
        Config = config;
    }

    public override void Load(bool hotReload)
    {
        RegisterListener<Listeners.OnMapStart>(OnMapStart);
        AddCommand("css_testwebhook", "测试 webhook 发送", OnTestWebhookCommand);
        AddCommand("testwebhook", "测试 webhook 发送（聊天可用）", OnTestWebhookCommand);
        AddCommand("css_webhookstatus", "查看 webhook 状态", OnWebhookStatusCommand);
        AddCommand("webhookstatus", "查看 webhook 状态（聊天可用）", OnWebhookStatusCommand);

        Server.PrintToConsole($"Webhook 配置: 启用={Config.EnableWebhook}, URL={Config.WebhookUrl}");

        Console.WriteLine($"{ModuleName} loaded successfully!");
    }

    [GameEventHandler]
    public HookResult OnPlayerConnect(EventPlayerConnect @event, GameEventInfo info)
    {
        if (!Config.EnableWebhook)
        {
            return HookResult.Continue;
        }

        var player = @event.Userid;
        if (player is null || !player.IsValid)
        {
            return HookResult.Continue;
        }

        var data = new PlayerConnectData
        {
            player_name = string.IsNullOrWhiteSpace(player.PlayerName) ? "未知玩家" : player.PlayerName,
            steamid = player.SteamID.ToString(),
            player_count = Utilities.GetPlayers().Count,
            max_players = Server.MaxPlayers,
        };

        _ = SendWebhookAndLogAsync("player_connect", data);

        return HookResult.Continue;
    }

    [GameEventHandler]
    public HookResult OnPlayerDisconnect(EventPlayerDisconnect @event, GameEventInfo info)
    {
        if (!Config.EnableWebhook)
        {
            return HookResult.Continue;
        }

        var player = @event.Userid;
        if (player is null || !player.IsValid)
        {
            return HookResult.Continue;
        }

        var reasonText = @event.Reason.ToString();
        var isKick = !string.IsNullOrWhiteSpace(reasonText)
            && reasonText.Contains("kicked", StringComparison.OrdinalIgnoreCase);

        object data;
        var eventType = "player_disconnect";

        if (isKick)
        {
            eventType = "player_kick";
            data = new PlayerKickData
            {
                player_name = string.IsNullOrWhiteSpace(player.PlayerName) ? "未知玩家" : player.PlayerName,
                steamid = player.SteamID.ToString(),
                admin_name = "未知",
                reason = reasonText,
                player_count = Utilities.GetPlayers().Count,
                max_players = Server.MaxPlayers,
            };
        }
        else
        {
            data = new PlayerDisconnectData
            {
                player_name = string.IsNullOrWhiteSpace(player.PlayerName) ? "未知玩家" : player.PlayerName,
                steamid = player.SteamID.ToString(),
                reason = reasonText,
                player_count = Utilities.GetPlayers().Count,
                max_players = Server.MaxPlayers,
            };
        }

        _ = SendWebhookAndLogAsync(eventType, data);

        return HookResult.Continue;
    }

    private void OnMapStart(string mapName)
    {
        if (!Config.EnableWebhook)
        {
            _lastMapName = mapName;
            return;
        }

        var data = new MapChangedData
        {
            new_map = string.IsNullOrWhiteSpace(mapName) ? (Server.MapName ?? "未知地图") : mapName,
            old_map = _lastMapName,
            time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
        };

        _lastMapName = data.new_map;

        _ = SendWebhookAndLogAsync("map_changed", data);
    }

    private void OnTestWebhookCommand(CCSPlayerController? player, CommandInfo command)
    {
        _ = TestWebhookCommand(player, command);
    }

    private async Task TestWebhookCommand(CCSPlayerController? player, CommandInfo command)
    {
        if (!Config.EnableWebhook)
        {
            command.ReplyToCommand("Webhook 已禁用");
            return;
        }

        var testData = new TestEventData
        {
            message = "Webhook 测试从服务器发送成功！时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
        };

        try
        {
            await WebhookSender.SendEventAsync("test", testData, Config).ConfigureAwait(false);
            _lastWebhookSendSucceeded = true;
            _lastWebhookSendAt = DateTime.Now;
            Server.NextFrame(() =>
            {
                Server.PrintToConsole($"{ModuleName} 发送了 test webhook");
                command.ReplyToCommand("Webhook 测试已发送，请检查 bot 群消息");
            });
        }
        catch (Exception exception)
        {
            _lastWebhookSendSucceeded = false;
            _lastWebhookSendAt = DateTime.Now;
            Server.NextFrame(() =>
            {
                Server.PrintToConsole($"{ModuleName} 发送 test webhook 失败: {exception}");
                command.ReplyToCommand("发送失败，请查看服务器控制台日志");
            });
        }
    }

    private async Task SendWebhookAndLogAsync(string eventType, object eventData)
    {
        try
        {
            await WebhookSender.SendEventAsync(eventType, eventData, Config).ConfigureAwait(false);
            Server.NextFrame(() =>
            {
                Server.PrintToConsole($"{ModuleName} 发送了 {eventType} webhook");
            });
        }
        catch (Exception exception)
        {
            Server.NextFrame(() =>
            {
                Server.PrintToConsole($"{ModuleName} 发送 {eventType} webhook 失败: {exception}");
            });
        }
    }

    private void OnWebhookStatusCommand(CCSPlayerController? player, CommandInfo command)
    {
        var lastSendStatus = _lastWebhookSendAt.HasValue
            ? (_lastWebhookSendSucceeded ? "成功" : "失败")
            : "无记录";
        var lastSendTime = _lastWebhookSendAt?.ToString("yyyy-MM-dd HH:mm:ss") ?? "无";

        command.ReplyToCommand(
            $"Webhook 状态: 启用={Config.EnableWebhook}, URL={Config.WebhookUrl}, 上次发送={lastSendStatus}, 时间={lastSendTime}"
        );
    }

}