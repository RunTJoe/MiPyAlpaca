using Newtonsoft.Json;

namespace AlpacaDotNet.Models;

/// <summary>
/// Server configuration loaded from servercfg.json
/// </summary>
public class ServerConfig
{
    [JsonProperty("discoveryPort")]
    public string DiscoveryPort { get; set; } = "32227";

    [JsonProperty("serverPort")]
    public string ServerPort { get; set; } = "20000";
}

/// <summary>
/// Switch configuration item from switch JSON files
/// </summary>
public class SwitchConfig
{
    [JsonProperty("switchnr")]
    public int SwitchNumber { get; set; }

    [JsonProperty("name")]
    public string Name { get; set; } = string.Empty;

    [JsonProperty("pincfg")]
    public PinConfig? PinConfig { get; set; }

    [JsonProperty("canwrite")]
    public bool CanWrite { get; set; }

    [JsonProperty("min")]
    public double Min { get; set; }

    [JsonProperty("max")]
    public double Max { get; set; }

    [JsonProperty("step")]
    public double Step { get; set; }

    [JsonProperty("swfct")]
    public string SwitchFunction { get; set; } = string.Empty;

    [JsonProperty("descr")]
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// Pin configuration for hardware switches
/// </summary>
public class PinConfig
{
    [JsonProperty("pin")]
    public int Pin { get; set; }

    [JsonProperty("pinfct")]
    public string PinFunction { get; set; } = string.Empty;

    [JsonProperty("initval")]
    public int? InitialValue { get; set; }

    [JsonProperty("freq")]
    public int? Frequency { get; set; }

    [JsonProperty("pull")]
    public string? Pull { get; set; }
}