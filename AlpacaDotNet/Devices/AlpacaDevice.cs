using AlpacaDotNet.Enums;
using AlpacaDotNet.Models;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;

namespace AlpacaDotNet.Devices;

/// <summary>
/// Base class for all ASCOM Alpaca devices
/// </summary>
public abstract class AlpacaDevice
{
    private static uint _serverTransactionCounter = 1;

    public int DeviceNumber { get; }
    public string Name { get; set; }
    public string Description { get; set; } = "No description";
    public string DriverInfo { get; set; } = "No driver info";
    public int InterfaceVersion { get; protected set; } = 1;
    public string DriverVersion { get; set; } = "1.0";
    public bool Connected { get; protected set; } = false;
    public string UniqueId { get; }
    public abstract DeviceType DeviceType { get; }

    protected AlpacaDevice(int deviceNumber, string name, string uniqueId)
    {
        DeviceNumber = deviceNumber;
        Name = name;
        UniqueId = uniqueId;
    }

    /// <summary>
    /// Creates a standard Alpaca response
    /// </summary>
    protected AlpacaResponse CreateResponse(uint clientTransactionId, object? value = null, int errorNumber = AlpacaErrorCodes.Ok, string errorMessage = "")
    {
        return new AlpacaResponse
        {
            Value = value,
            ClientTransactionID = clientTransactionId,
            ServerTransactionID = GetNextServerTransactionId(),
            ErrorNumber = errorNumber,
            ErrorMessage = errorMessage
        };
    }

    /// <summary>
    /// Gets the next server transaction ID
    /// </summary>
    private static uint GetNextServerTransactionId()
    {
        return _serverTransactionCounter++;
    }

    /// <summary>
    /// Validates client transaction ID and client ID from request parameters
    /// </summary>
    protected (uint clientTransactionId, uint clientId) ValidateCommonParameters(IQueryCollection query, IFormCollection? form)
    {
        string? clientTransactionIdStr = GetParameter(query, form, "ClientTransactionID");
        string? clientIdStr = GetParameter(query, form, "ClientID");

        if (string.IsNullOrEmpty(clientTransactionIdStr) || !uint.TryParse(clientTransactionIdStr, out uint clientTransactionId))
        {
            throw new ArgumentException("Invalid or missing ClientTransactionID");
        }

        if (string.IsNullOrEmpty(clientIdStr) || !uint.TryParse(clientIdStr, out uint clientId))
        {
            throw new ArgumentException("Invalid or missing ClientID");
        }

        return (clientTransactionId, clientId);
    }

    /// <summary>
    /// Gets a parameter from either query string or form data (case insensitive for GET, case sensitive for PUT)
    /// </summary>
    protected string? GetParameter(IQueryCollection query, IFormCollection? form, string parameterName)
    {
        // For PUT requests, check form data first (case sensitive)
        if (form != null && form.ContainsKey(parameterName))
        {
            return form[parameterName];
        }

        // For GET requests or as fallback, check query string (case insensitive)
        foreach (var kvp in query)
        {
            if (string.Equals(kvp.Key, parameterName, StringComparison.OrdinalIgnoreCase))
            {
                return kvp.Value;
            }
        }

        return null;
    }

    // Common device properties

    public virtual AlpacaResponse GetConnected(IQueryCollection query, IFormCollection? form = null)
    {
        var (clientTransactionId, _) = ValidateCommonParameters(query, form);
        return CreateResponse(clientTransactionId, Connected);
    }

    public virtual AlpacaResponse SetConnected(IQueryCollection query, IFormCollection form)
    {
        var (clientTransactionId, _) = ValidateCommonParameters(query, form);
        
        string? connectedStr = GetParameter(query, form, "Connected");
        if (string.IsNullOrEmpty(connectedStr))
        {
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, "Connected parameter is required");
        }

        if (!bool.TryParse(connectedStr, out bool connected))
        {
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, "Connected parameter must be true or false");
        }

        Connected = connected;
        Console.WriteLine($"Device {Name} connection set to: {Connected}");
        return CreateResponse(clientTransactionId);
    }

    public virtual AlpacaResponse GetName(IQueryCollection query, IFormCollection? form = null)
    {
        var (clientTransactionId, _) = ValidateCommonParameters(query, form);
        return CreateResponse(clientTransactionId, Name);
    }

    public virtual AlpacaResponse GetDescription(IQueryCollection query, IFormCollection? form = null)
    {
        var (clientTransactionId, _) = ValidateCommonParameters(query, form);
        return CreateResponse(clientTransactionId, Description);
    }

    public virtual AlpacaResponse GetDriverInfo(IQueryCollection query, IFormCollection? form = null)
    {
        var (clientTransactionId, _) = ValidateCommonParameters(query, form);
        return CreateResponse(clientTransactionId, DriverInfo);
    }

    public virtual AlpacaResponse GetDriverVersion(IQueryCollection query, IFormCollection? form = null)
    {
        var (clientTransactionId, _) = ValidateCommonParameters(query, form);
        return CreateResponse(clientTransactionId, DriverVersion);
    }

    public virtual AlpacaResponse GetInterfaceVersion(IQueryCollection query, IFormCollection? form = null)
    {
        var (clientTransactionId, _) = ValidateCommonParameters(query, form);
        return CreateResponse(clientTransactionId, InterfaceVersion);
    }

    public virtual AlpacaResponse GetSupportedActions(IQueryCollection query, IFormCollection? form = null)
    {
        var (clientTransactionId, _) = ValidateCommonParameters(query, form);
        return CreateResponse(clientTransactionId, new string[0]);
    }

    /// <summary>
    /// Returns a simple setup page for the device
    /// </summary>
    public virtual string GetSetupPage()
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <title>{Name} Setup</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 20px; }}
        .container {{ max-width: 600px; margin: 0 auto; }}
        h1 {{ color: #333; }}
    </style>
</head>
<body>
    <div class=""container"">
        <h1>{Name} Setup</h1>
        <p>Device Type: {DeviceType}</p>
        <p>Device Number: {DeviceNumber}</p>
        <p>Unique ID: {UniqueId}</p>
        <p>Driver Version: {DriverVersion}</p>
        <p>Interface Version: {InterfaceVersion}</p>
        <p>This is a basic setup page for the {Name} device.</p>
    </div>
</body>
</html>";
    }
}