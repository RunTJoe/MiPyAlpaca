using System.Net;
using System.Net.Sockets;
using System.Text;
using AlpacaDotNet.Devices;
using AlpacaDotNet.Enums;
using AlpacaDotNet.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;

namespace AlpacaDotNet;

/// <summary>
/// Core ASCOM Alpaca server implementation
/// </summary>
public class AlpacaServer
{
    private static uint _serverTransactionCounter = 1;
    
    private readonly Dictionary<DeviceType, List<AlpacaDevice>> _devices = new();
    private readonly ServerConfig _config;
    private readonly ServerDescription _serverDescription;
    private WebApplication? _app;
    private UdpClient? _discoveryListener;
    private CancellationTokenSource? _discoveryTokenSource;

    public AlpacaServer(string serverName, string manufacturer, string manufacturerVersion, string location)
    {
        _serverDescription = new ServerDescription
        {
            ServerName = serverName,
            Manufacturer = manufacturer,
            ManufacturerVersion = manufacturerVersion,
            Location = location
        };

        // Initialize device collections
        foreach (DeviceType deviceType in Enum.GetValues<DeviceType>())
        {
            _devices[deviceType] = new List<AlpacaDevice>();
        }

        // Load configuration
        _config = LoadConfiguration();
        
        Console.WriteLine($"AlpacaServer initialized: {serverName} by {manufacturer}");
    }

    private ServerConfig LoadConfiguration()
    {
        string configFile = Path.Combine("Config", "servercfg.json");
        
        try
        {
            if (File.Exists(configFile))
            {
                string json = File.ReadAllText(configFile);
                var config = JsonConvert.DeserializeObject<ServerConfig>(json);
                Console.WriteLine($"Loaded server configuration from {configFile}");
                return config ?? new ServerConfig();
            }
            else
            {
                Console.WriteLine($"Configuration file {configFile} not found. Using defaults.");
                return new ServerConfig();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading configuration: {ex.Message}. Using defaults.");
            return new ServerConfig();
        }
    }

    /// <summary>
    /// Installs a device on the Alpaca server
    /// </summary>
    public void InstallDevice(AlpacaDevice device)
    {
        _devices[device.DeviceType].Add(device);
        Console.WriteLine($"Installed device: {device.DeviceType} #{device.DeviceNumber} - {device.Name}");
    }

    /// <summary>
    /// Starts the Alpaca server
    /// </summary>
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        // Start UDP discovery service
        StartDiscoveryService();

        // Build and configure web application
        var builder = WebApplication.CreateBuilder();
        
        builder.WebHost.UseUrls($"http://*:{_config.ServerPort}");
        builder.Services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.AllowAnyOrigin()
                      .AllowAnyMethod()
                      .AllowAnyHeader();
            });
        });

        _app = builder.Build();
        _app.UseCors();

        // Configure routes
        ConfigureRoutes(_app);

        Console.WriteLine($"Starting Alpaca server on port {_config.ServerPort}");
        Console.WriteLine($"Discovery service listening on port {_config.DiscoveryPort}");

        await _app.RunAsync(cancellationToken);
    }

    /// <summary>
    /// Stops the Alpaca server
    /// </summary>
    public async Task StopAsync()
    {
        _discoveryTokenSource?.Cancel();
        _discoveryListener?.Close();
        
        if (_app != null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
        
        Console.WriteLine("Alpaca server stopped");
    }

    private void ConfigureRoutes(WebApplication app)
    {
        // Root redirect to setup
        app.MapGet("/", () => Results.Redirect("/setup"));

        // Management API
        app.MapGet("/management/apiversions", HandleGetApiVersions);
        app.MapGet("/management/v1/description", HandleGetDescription);
        app.MapGet("/management/v1/configureddevices", HandleGetConfiguredDevices);

        // Device API endpoints
        app.MapGet("/api/v1/{deviceType}/{deviceNumber:int}/{method}", HandleDeviceApiGet);
        app.MapPut("/api/v1/{deviceType}/{deviceNumber:int}/{method}", HandleDeviceApiPut);

        // Setup pages
        app.MapGet("/setup", HandleSetup);
        app.MapGet("/setup/v1/{deviceType}/{deviceNumber:int}/setup", HandleDeviceSetup);
        app.MapPost("/setup/v1/{deviceType}/{deviceNumber:int}/setup", HandleDeviceSetup);
    }

    private IResult HandleGetApiVersions(HttpContext context)
    {
        var response = new ApiVersionsResponse
        {
            Value = [1],
            ClientTransactionID = GetClientTransactionId(context.Request.Query),
            ServerTransactionID = GetNextServerTransactionId()
        };

        return Results.Json(response);
    }

    private IResult HandleGetDescription(HttpContext context)
    {
        var response = new
        {
            Value = _serverDescription,
            ClientTransactionID = GetClientTransactionId(context.Request.Query),
            ServerTransactionID = GetNextServerTransactionId()
        };

        return Results.Json(response);
    }

    private IResult HandleGetConfiguredDevices(HttpContext context)
    {
        var configuredDevices = new List<ConfiguredDevice>();

        foreach (var deviceTypeGroup in _devices)
        {
            for (int i = 0; i < deviceTypeGroup.Value.Count; i++)
            {
                var device = deviceTypeGroup.Value[i];
                configuredDevices.Add(new ConfiguredDevice
                {
                    DeviceName = device.Name,
                    DeviceType = device.DeviceType.ToApiString(),
                    DeviceNumber = device.DeviceNumber,
                    UniqueID = device.UniqueId
                });
            }
        }

        var response = new
        {
            Value = configuredDevices,
            ClientTransactionID = GetClientTransactionId(context.Request.Query),
            ServerTransactionID = GetNextServerTransactionId()
        };

        return Results.Json(response);
    }

    private IResult HandleDeviceApiGet(string deviceType, int deviceNumber, string method, HttpContext context)
    {
        try
        {
            var device = GetDevice(deviceType, deviceNumber);
            if (device == null)
            {
                return Results.NotFound($"Device {deviceType} #{deviceNumber} not found");
            }

            var result = CallDeviceMethod(device, method, context.Request.Query, null);
            return Results.Json(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in device API GET {deviceType}/{deviceNumber}/{method}: {ex.Message}");
            return Results.Problem($"Error processing request: {ex.Message}", statusCode: 400);
        }
    }

    private async Task<IResult> HandleDeviceApiPut(string deviceType, int deviceNumber, string method, HttpContext context)
    {
        try
        {
            var device = GetDevice(deviceType, deviceNumber);
            if (device == null)
            {
                return Results.NotFound($"Device {deviceType} #{deviceNumber} not found");
            }

            var form = await context.Request.ReadFormAsync();
            var result = CallDeviceMethod(device, method, context.Request.Query, form);
            return Results.Json(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in device API PUT {deviceType}/{deviceNumber}/{method}: {ex.Message}");
            return Results.Problem($"Error processing request: {ex.Message}", statusCode: 400);
        }
    }

    private IResult HandleSetup(HttpContext context)
    {
        var html = $@"
<!DOCTYPE html>
<html>
<head>
    <title>AlpacaDotNet Server Setup</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 20px; background-color: rgb(249, 177, 59); }}
        .container {{ max-width: 800px; margin: 0 auto; background-color: white; padding: 20px; border-radius: 5px; }}
        h1 {{ color: #333; text-align: center; }}
        .device {{ margin: 10px 0; padding: 10px; border: 1px solid #ddd; border-radius: 5px; }}
        a {{ color: #0066cc; text-decoration: none; }}
        a:hover {{ text-decoration: underline; }}
    </style>
</head>
<body>
    <div class=""container"">
        <h1>AlpacaDotNet Server Setup</h1>
        <p><strong>Server:</strong> {_serverDescription.ServerName}</p>
        <p><strong>Manufacturer:</strong> {_serverDescription.Manufacturer}</p>
        <p><strong>Version:</strong> {_serverDescription.ManufacturerVersion}</p>
        <p><strong>Location:</strong> {_serverDescription.Location}</p>
        <p><strong>Server Port:</strong> {_config.ServerPort}</p>
        <p><strong>Discovery Port:</strong> {_config.DiscoveryPort}</p>
        
        <h2>Configured Devices</h2>
        {string.Join("", _devices.SelectMany(kvp => kvp.Value.Select(device => $@"
        <div class=""device"">
            <strong>{device.DeviceType} #{device.DeviceNumber}: {device.Name}</strong><br>
            <small>Unique ID: {device.UniqueId}</small><br>
            <a href=""/setup/v1/{device.DeviceType.ToApiString()}/{device.DeviceNumber}/setup"">Device Setup</a>
        </div>")))}
        
        {(_devices.Values.All(list => list.Count == 0) ? "<p>No devices configured.</p>" : "")}
    </div>
</body>
</html>";

        return Results.Content(html, "text/html");
    }

    private IResult HandleDeviceSetup(string deviceType, int deviceNumber, HttpContext context)
    {
        var device = GetDevice(deviceType, deviceNumber);
        if (device == null)
        {
            return Results.NotFound($"Device {deviceType} #{deviceNumber} not found");
        }

        var html = device.GetSetupPage();
        return Results.Content(html, "text/html");
    }

    private AlpacaDevice? GetDevice(string deviceTypeString, int deviceNumber)
    {
        try
        {
            var deviceType = DeviceTypeExtensions.FromApiString(deviceTypeString);
            var devices = _devices[deviceType];
            return devices.FirstOrDefault(d => d.DeviceNumber == deviceNumber);
        }
        catch
        {
            return null;
        }
    }

    private AlpacaResponse CallDeviceMethod(AlpacaDevice device, string method, IQueryCollection query, IFormCollection? form)
    {
        try
        {
            // Validate common parameters
            var (clientTransactionId, clientId) = ValidateCommonParameters(query, form);

            return method.ToLowerInvariant() switch
            {
                "connected" when form == null => device.GetConnected(query),
                "connected" when form != null => device.SetConnected(query, form),
                "name" => device.GetName(query),
                "description" => device.GetDescription(query),
                "driverinfo" => device.GetDriverInfo(query),
                "driverversion" => device.GetDriverVersion(query),
                "interfaceversion" => device.GetInterfaceVersion(query),
                "supportedactions" => device.GetSupportedActions(query),

                // Switch-specific methods
                "maxswitch" when device is SwitchDevice switchDevice => switchDevice.GetMaxSwitch(query),
                "getswitchvalue" when device is SwitchDevice switchDevice => switchDevice.GetSwitchValue(query),
                "setswitchvalue" when device is SwitchDevice switchDevice && form != null => switchDevice.SetSwitchValue(query, form),
                "getswitch" when device is SwitchDevice switchDevice => switchDevice.GetSwitch(query),
                "setswitch" when device is SwitchDevice switchDevice && form != null => switchDevice.SetSwitch(query, form),
                "getswitchname" when device is SwitchDevice switchDevice => switchDevice.GetSwitchName(query),
                "setswitchname" when device is SwitchDevice switchDevice && form != null => switchDevice.SetSwitchName(query, form),
                "canwrite" when device is SwitchDevice switchDevice => switchDevice.GetCanWrite(query),
                "getswitchdescription" when device is SwitchDevice switchDevice => switchDevice.GetSwitchDescription(query),
                "minswitchvalue" when device is SwitchDevice switchDevice => switchDevice.GetMinSwitchValue(query),
                "maxswitchvalue" when device is SwitchDevice switchDevice => switchDevice.GetMaxSwitchValue(query),
                "switchstep" when device is SwitchDevice switchDevice => switchDevice.GetSwitchStep(query),

                _ => new AlpacaResponse
                {
                    ClientTransactionID = clientTransactionId,
                    ServerTransactionID = GetNextServerTransactionId(),
                    ErrorNumber = AlpacaErrorCodes.NotImplemented,
                    ErrorMessage = $"Method '{method}' not implemented"
                }
            };
        }
        catch (ArgumentException ex)
        {
            return new AlpacaResponse
            {
                ClientTransactionID = GetClientTransactionId(query),
                ServerTransactionID = GetNextServerTransactionId(),
                ErrorNumber = AlpacaErrorCodes.InvalidValue,
                ErrorMessage = ex.Message
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error calling device method {method}: {ex}");
            return new AlpacaResponse
            {
                ClientTransactionID = GetClientTransactionId(query),
                ServerTransactionID = GetNextServerTransactionId(),
                ErrorNumber = AlpacaErrorCodes.InvalidValue,
                ErrorMessage = $"Internal error: {ex.Message}"
            };
        }
    }

    private void StartDiscoveryService()
    {
        _discoveryTokenSource = new CancellationTokenSource();
        
        Task.Run(async () =>
        {
            try
            {
                if (!int.TryParse(_config.DiscoveryPort, out int discoveryPort))
                {
                    discoveryPort = 32227;
                }

                _discoveryListener = new UdpClient(discoveryPort);
                Console.WriteLine($"Discovery service started on port {discoveryPort}");

                while (!_discoveryTokenSource.Token.IsCancellationRequested)
                {
                    try
                    {
                        var result = await _discoveryListener.ReceiveAsync();
                        Console.WriteLine($"Discovery request received from {result.RemoteEndPoint}");

                        var response = JsonConvert.SerializeObject(new { AlpacaPort = _config.ServerPort });
                        var responseBytes = Encoding.UTF8.GetBytes(response);

                        await _discoveryListener.SendAsync(responseBytes, responseBytes.Length, result.RemoteEndPoint);
                        Console.WriteLine($"Discovery response sent to {result.RemoteEndPoint}");
                    }
                    catch (ObjectDisposedException)
                    {
                        // Expected when shutting down
                        break;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error in discovery service: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error starting discovery service: {ex.Message}");
            }
        }, _discoveryTokenSource.Token);
    }

    private static (uint clientTransactionId, uint clientId) ValidateCommonParameters(IQueryCollection query, IFormCollection? form)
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

    private static string? GetParameter(IQueryCollection query, IFormCollection? form, string parameterName)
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

    private static uint GetClientTransactionId(IQueryCollection query)
    {
        string? clientTransactionIdStr = GetParameter(query, null, "ClientTransactionID");
        uint.TryParse(clientTransactionIdStr, out uint clientTransactionId);
        return clientTransactionId;
    }

    private static uint GetNextServerTransactionId()
    {
        return _serverTransactionCounter++;
    }
}