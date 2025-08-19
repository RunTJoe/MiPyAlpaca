namespace AlpacaDotNet.Enums;

/// <summary>
/// ASCOM Alpaca device types as defined in the specification
/// </summary>
public enum DeviceType
{
    Camera,
    CoverCalibrator,
    Dome,
    FilterWheel,
    Focuser,
    ObservingConditions,
    Rotator,
    SafetyMonitor,
    Switch,
    Telescope
}

/// <summary>
/// Extension methods for DeviceType enum
/// </summary>
public static class DeviceTypeExtensions
{
    public static string ToApiString(this DeviceType deviceType)
    {
        return deviceType switch
        {
            DeviceType.Camera => "camera",
            DeviceType.CoverCalibrator => "covercalibrator",
            DeviceType.Dome => "dome",
            DeviceType.FilterWheel => "filterwheel",
            DeviceType.Focuser => "focuser",
            DeviceType.ObservingConditions => "observingconditions",
            DeviceType.Rotator => "rotator",
            DeviceType.SafetyMonitor => "safetymonitor",
            DeviceType.Switch => "switch",
            DeviceType.Telescope => "telescope",
            _ => throw new ArgumentOutOfRangeException(nameof(deviceType), deviceType, null)
        };
    }

    public static DeviceType FromApiString(string apiString)
    {
        return apiString.ToLowerInvariant() switch
        {
            "camera" => DeviceType.Camera,
            "covercalibrator" => DeviceType.CoverCalibrator,
            "dome" => DeviceType.Dome,
            "filterwheel" => DeviceType.FilterWheel,
            "focuser" => DeviceType.Focuser,
            "observingconditions" => DeviceType.ObservingConditions,
            "rotator" => DeviceType.Rotator,
            "safetymonitor" => DeviceType.SafetyMonitor,
            "switch" => DeviceType.Switch,
            "telescope" => DeviceType.Telescope,
            _ => throw new ArgumentException($"Unknown device type: {apiString}", nameof(apiString))
        };
    }
}