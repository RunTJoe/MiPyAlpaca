using AlpacaDotNet;
using AlpacaDotNet.Devices;

Console.WriteLine("==================================================");
Console.WriteLine("       AlpacaDotNet ASCOM Alpaca Server");
Console.WriteLine("==================================================");
Console.WriteLine();

// Create Alpaca Server
var server = new AlpacaServer(
    serverName: "AlpacaDotNet Server",
    manufacturer: "AlpacaDotNet Team", 
    manufacturerVersion: "1.0.0",
    location: "Unknown"
);

// Install a switch device
var switchDevice = new SwitchDevice(
    deviceNumber: 0,
    name: "AlpacaDotNet Switch",
    uniqueId: "2fba39e5-e84b-4d68-8aa5-fae287abc02d",
    configFile: Path.Combine("Config", "switch0.json")
);

server.InstallDevice(switchDevice);

Console.WriteLine();
Console.WriteLine("Server starting...");
Console.WriteLine("Press Ctrl+C to stop the server");
Console.WriteLine();

// Handle Ctrl+C gracefully
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
    Console.WriteLine("Shutdown requested...");
};

try
{
    // Start the server
    await server.StartAsync(cts.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("Server shutdown completed.");
}
catch (Exception ex)
{
    Console.WriteLine($"Server error: {ex.Message}");
}
finally
{
    await server.StopAsync();
}
