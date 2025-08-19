namespace AlpacaDotNet.Enums;

/// <summary>
/// ASCOM Alpaca error codes as defined in the specification
/// </summary>
public static class AlpacaErrorCodes
{
    public const int Ok = 0;
    public const int NotImplemented = 1024;
    public const int InvalidValue = 1025;
    public const int ValueNotSet = 1026;
    public const int NotConnected = 1031;
    public const int InvalidWhileParked = 1032;
    public const int InvalidWhileSlaved = 1033;
    public const int InvalidOperationState = 1034;
    public const int ActionNotImplemented = 1036;
}