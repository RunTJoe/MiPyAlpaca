# AlpacaDotNet - ASCOM Alpaca Server for .NET 8

AlpacaDotNet is a complete C# implementation of the ASCOM Alpaca protocol targeting .NET 8, providing a cross-platform solution for astronomical device control.

## Features

- **Complete ASCOM Alpaca Protocol Implementation** - Full compliance with ASCOM Alpaca specification
- **Cross-Platform** - Runs on Windows, Linux, and macOS using .NET 8
- **HTTP REST API** - ASP.NET Core Minimal APIs for all device endpoints
- **UDP Discovery Protocol** - Automatic device discovery on network
- **Switch Device Support** - Full implementation of ASCOM Switch interface
- **Hardware Abstraction** - Extensible hardware interface with stub implementations
- **Console Application** - Service-ready with proper logging and configuration
- **Extensible Architecture** - Easy to add support for other ASCOM device types

## Project Structure

```
AlpacaDotNet/
├── Config/                    # Configuration files
│   ├── servercfg.json        # Server configuration (ports, etc.)
│   └── switch0.json          # Sample switch device configuration
├── Devices/                   # Device implementations
│   ├── AlpacaDevice.cs       # Base class for all ASCOM devices
│   └── SwitchDevice.cs       # Switch device implementation
├── Enums/                     # Enumerations and constants
│   ├── AlpacaErrorCodes.cs   # ASCOM error codes
│   └── DeviceTypes.cs        # Device type definitions
├── Hardware/                  # Hardware abstraction layer
│   └── HardwareAbstraction.cs # GPIO/PWM/ADC interfaces and stubs
├── Models/                    # Data models
│   ├── AlpacaModels.cs       # API response models
│   └── ConfigModels.cs       # Configuration models
├── AlpacaServer.cs           # Core server implementation
└── Program.cs                # Application entry point
```

## Configuration

### Server Configuration (`Config/servercfg.json`)
```json
{
  "discoveryPort": "32227",
  "serverPort": "20000"
}
```

### Switch Configuration (`Config/switch0.json`)
```json
[
  {
    "switchnr": 0,
    "name": "GPIO OUT",
    "pincfg": {
      "pin": 15,
      "pinfct": "OUTP",
      "initval": 1
    },
    "canwrite": true,
    "min": 0,
    "max": 1,
    "step": 1,
    "swfct": "AlpacaDotNetPin",
    "descr": "Output test pin"
  }
]
```

## Running the Server

### Prerequisites
- .NET 8 SDK installed
- Available ports: 20000 (HTTP) and 32227 (UDP Discovery)

### Build and Run
```bash
cd AlpacaDotNet
dotnet build
dotnet run
```

The server will start and display:
```
==================================================
       AlpacaDotNet ASCOM Alpaca Server
==================================================

Server starting...
Press Ctrl+C to stop the server
Discovery service listening on port 32227
Now listening on: http://[::]:20000
```

## API Endpoints

### Management API
- `GET /management/apiversions` - Get supported API versions
- `GET /management/v1/description` - Get server description
- `GET /management/v1/configureddevices` - Get list of configured devices

### Device API (Switch)
- `GET /api/v1/switch/0/connected` - Get connection status
- `PUT /api/v1/switch/0/connected` - Set connection status
- `GET /api/v1/switch/0/maxswitch` - Get number of switches
- `GET /api/v1/switch/0/getswitchvalue?Id=0` - Get switch value
- `PUT /api/v1/switch/0/setswitchvalue` - Set switch value
- And many more switch-specific endpoints...

### Setup Pages
- `GET /setup` - Server setup page
- `GET /setup/v1/switch/0/setup` - Device setup page

## Hardware Abstraction

The hardware layer uses interfaces that can be implemented for real hardware:

```csharp
public interface IGpioPin
{
    int PinNumber { get; }
    void SetValue(int value);
    int GetValue();
}
```

Current implementation includes stub classes that log to console for demonstration purposes.

## Extending for Real Hardware

To use real hardware (e.g., Raspberry Pi GPIO), implement the hardware interfaces:

1. Create concrete implementations of `IGpioPin`, `IPwmPin`, `IAdcPin`
2. Update the switch device's `InitializePin` method to use real hardware
3. Install appropriate NuGet packages for your hardware platform

## ASCOM Compatibility

AlpacaDotNet follows the ASCOM Alpaca specification and should be compatible with:
- ASCOM clients and applications
- N.I.N.A. (Nighttime Imaging 'N' Astronomy)
- ASCOM Remote
- Custom Alpaca clients

## Development

The codebase is designed for maintainability and extensibility:

- **Base Device Class**: `AlpacaDevice` provides common functionality
- **Device-Specific Classes**: Inherit from base and implement device-specific methods
- **Hardware Abstraction**: Separate interface from implementation
- **Configuration-Driven**: JSON-based configuration for flexibility
- **Error Handling**: Proper ASCOM error codes and messages
- **Logging**: Console output for debugging and monitoring

## License

This project is part of the MiPyAlpaca repository and follows the same licensing terms.