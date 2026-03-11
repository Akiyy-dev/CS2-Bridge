using System.Text.Json.Serialization;

namespace CS2_Bridge.Models;

public record EventPayload
{
    public required string @event { get; init; }
    public required object data { get; init; }
}

public record TestEventData
{
    public string? message { get; init; }
}

public record PlayerConnectData
{
    public required string player_name { get; init; }
    public required string steamid { get; init; }
    public int player_count { get; init; }
    public int max_players { get; init; }
}

public record PlayerDisconnectData
{
    public required string player_name { get; init; }
    public required string steamid { get; init; }
    public string? reason { get; init; }
    public int player_count { get; init; }
    public int max_players { get; init; }
}

public record PlayerKickData
{
    public required string player_name { get; init; }
    public required string steamid { get; init; }
    public string? admin_name { get; init; }
    public string? reason { get; init; }
    public int player_count { get; init; }
    public int max_players { get; init; }
}

public record MapChangedData
{
    public required string new_map { get; init; }
    public string? old_map { get; init; }
    public string? time { get; init; }
}
