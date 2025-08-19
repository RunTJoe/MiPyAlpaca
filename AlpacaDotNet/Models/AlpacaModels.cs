using Newtonsoft.Json;

namespace AlpacaDotNet.Models;

/// <summary>
/// Standard ASCOM Alpaca response structure
/// </summary>
public class AlpacaResponse
{
    [JsonProperty("Value")]
    public object? Value { get; set; }

    [JsonProperty("ClientTransactionID")]
    public uint ClientTransactionID { get; set; }

    [JsonProperty("ServerTransactionID")]
    public uint ServerTransactionID { get; set; }

    [JsonProperty("ErrorNumber")]
    public int ErrorNumber { get; set; }

    [JsonProperty("ErrorMessage")]
    public string ErrorMessage { get; set; } = string.Empty;
}

/// <summary>
/// Server management API versions response
/// </summary>
public class ApiVersionsResponse
{
    [JsonProperty("Value")]
    public int[] Value { get; set; } = [1];

    [JsonProperty("ClientTransactionID")]
    public uint ClientTransactionID { get; set; }

    [JsonProperty("ServerTransactionID")]
    public uint ServerTransactionID { get; set; }
}

/// <summary>
/// Server description for management API
/// </summary>
public class ServerDescription
{
    [JsonProperty("ServerName")]
    public string ServerName { get; set; } = string.Empty;

    [JsonProperty("Manufacturer")]
    public string Manufacturer { get; set; } = string.Empty;

    [JsonProperty("ManufacturerVersion")]
    public string ManufacturerVersion { get; set; } = string.Empty;

    [JsonProperty("Location")]
    public string Location { get; set; } = string.Empty;
}

/// <summary>
/// Configured device information for management API
/// </summary>
public class ConfiguredDevice
{
    [JsonProperty("DeviceName")]
    public string DeviceName { get; set; } = string.Empty;

    [JsonProperty("DeviceType")]
    public string DeviceType { get; set; } = string.Empty;

    [JsonProperty("DeviceNumber")]
    public int DeviceNumber { get; set; }

    [JsonProperty("UniqueID")]
    public string UniqueID { get; set; } = string.Empty;
}