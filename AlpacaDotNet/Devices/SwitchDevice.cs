using AlpacaDotNet.Enums;
using AlpacaDotNet.Hardware;
using AlpacaDotNet.Models;
using Microsoft.AspNetCore.Http;
using Newtonsoft.Json;

namespace AlpacaDotNet.Devices;

/// <summary>
/// ASCOM Alpaca Switch device implementation reflecting the Python logic
/// </summary>
public class SwitchDevice : AlpacaDevice
{
    protected List<SwitchConfig> _switchConfigs = new();
    protected List<double> _switchValues = new();
    protected List<object?> _hardwarePins = new();

    public override DeviceType DeviceType => DeviceType.Switch;

    public SwitchDevice(int deviceNumber, string name, string uniqueId, string configFile) 
        : base(deviceNumber, name, uniqueId)
    {
        InterfaceVersion = 2; // Switch interface version 2
        DriverInfo = "AlpacaDotNet ASCOM Alpaca Switch Driver";
        DriverVersion = "1.0";
        Description = "AlpacaDotNet switch device";

        LoadConfiguration(configFile);
        InitializeHardware();
    }

    protected virtual void LoadConfiguration(string configFile)
    {
        try
        {
            if (File.Exists(configFile))
            {
                string json = File.ReadAllText(configFile);
                _switchConfigs = JsonConvert.DeserializeObject<List<SwitchConfig>>(json) ?? new List<SwitchConfig>();
                
                // Initialize switch values
                _switchValues.Clear();
                _hardwarePins.Clear();
                for (int i = 0; i < _switchConfigs.Count; i++)
                {
                    _switchValues.Add(0.0);
                    _hardwarePins.Add(null);
                }
                
                Console.WriteLine($"Loaded {_switchConfigs.Count} switch configurations from {configFile}");
            }
            else
            {
                Console.WriteLine($"Configuration file {configFile} not found. Creating empty configuration.");
                _switchConfigs = new List<SwitchConfig>();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading switch configuration: {ex.Message}");
            _switchConfigs = new List<SwitchConfig>();
        }
    }

    protected virtual void InitializeHardware()
    {
        for (int i = 0; i < _switchConfigs.Count; i++)
        {
            var config = _switchConfigs[i];
            if (config.PinConfig != null && config.SwitchFunction == "AlpacaDotNetPin")
            {
                InitializePin(i, config);
            }
        }
    }

    protected virtual void InitializePin(int index, SwitchConfig config)
    {
        if (config.PinConfig == null) return;

        var pinConfig = config.PinConfig;
        
        switch (pinConfig.PinFunction?.ToUpperInvariant())
        {
            case "OUTP":
                var outputPin = new StubGpioPin(pinConfig.Pin, pinConfig.InitialValue ?? 0);
                _hardwarePins[index] = outputPin;
                if (pinConfig.InitialValue.HasValue)
                {
                    _switchValues[index] = pinConfig.InitialValue.Value;
                    outputPin.SetValue(pinConfig.InitialValue.Value);
                }
                break;

            case "INP":
                var inputPin = new StubGpioPin(pinConfig.Pin);
                _hardwarePins[index] = inputPin;
                break;

            case "PWM":
                var pwmPin = new StubPwmPin(pinConfig.Pin, pinConfig.Frequency ?? 1000, pinConfig.InitialValue ?? 0);
                _hardwarePins[index] = pwmPin;
                if (pinConfig.InitialValue.HasValue)
                {
                    _switchValues[index] = pinConfig.InitialValue.Value;
                }
                break;

            case "ADC":
                var adcPin = new StubAdcPin(pinConfig.Pin);
                _hardwarePins[index] = adcPin;
                break;

            default:
                Console.WriteLine($"Unknown pin function: {pinConfig.PinFunction}");
                break;
        }
    }

    protected virtual int GetSwitchId(IQueryCollection query, IFormCollection? form)
    {
        string? idStr = GetParameter(query, form, "Id") ?? GetParameter(query, form, "ID"); // N.I.N.A compatibility

        if (string.IsNullOrEmpty(idStr) || !int.TryParse(idStr, out int id))
        {
            throw new ArgumentException("Switch ID invalid");
        }

        if (id < 0 || id >= _switchConfigs.Count)
        {
            throw new ArgumentException("Switch ID out of range or missing");
        }

        return id;
    }

    // Switch-specific API methods

    public virtual AlpacaResponse GetMaxSwitch(IQueryCollection query, IFormCollection? form = null)
    {
        var (clientTransactionId, _) = ValidateCommonParameters(query, form);
        return CreateResponse(clientTransactionId, _switchConfigs.Count);
    }

    public virtual AlpacaResponse GetSwitchValue(IQueryCollection query, IFormCollection? form = null)
    {
        try
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            int id = GetSwitchId(query, form);
            double value = GetSwitchValueInternal(id);
            return CreateResponse(clientTransactionId, value);
        }
        catch (ArgumentException ex)
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, ex.Message);
        }
    }

    public virtual AlpacaResponse SetSwitchValue(IQueryCollection query, IFormCollection form)
    {
        try
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            int id = GetSwitchId(query, form);
            
            string? valueStr = GetParameter(query, form, "Value");
            if (string.IsNullOrEmpty(valueStr) || !double.TryParse(valueStr, out double value))
            {
                return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, "Invalid Value parameter");
            }

            SetSwitchValueInternal(id, value);
            return CreateResponse(clientTransactionId);
        }
        catch (ArgumentException ex)
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, ex.Message);
        }
    }

    public virtual AlpacaResponse GetSwitch(IQueryCollection query, IFormCollection? form = null)
    {
        try
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            int id = GetSwitchId(query, form);
            bool value = GetSwitchInternal(id);
            return CreateResponse(clientTransactionId, value);
        }
        catch (ArgumentException ex)
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, ex.Message);
        }
    }

    public virtual AlpacaResponse SetSwitch(IQueryCollection query, IFormCollection form)
    {
        try
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            int id = GetSwitchId(query, form);
            
            string? valueStr = GetParameter(query, form, "State");
            if (string.IsNullOrEmpty(valueStr) || !bool.TryParse(valueStr, out bool value))
            {
                return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, "Invalid State parameter");
            }

            SetSwitchInternal(id, value);
            return CreateResponse(clientTransactionId);
        }
        catch (ArgumentException ex)
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, ex.Message);
        }
    }

    public virtual AlpacaResponse GetSwitchName(IQueryCollection query, IFormCollection? form = null)
    {
        try
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            int id = GetSwitchId(query, form);
            string name = _switchConfigs[id].Name;
            return CreateResponse(clientTransactionId, name);
        }
        catch (ArgumentException ex)
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, ex.Message);
        }
    }

    public virtual AlpacaResponse SetSwitchName(IQueryCollection query, IFormCollection form)
    {
        try
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            int id = GetSwitchId(query, form);
            
            string? name = GetParameter(query, form, "Name");
            if (string.IsNullOrEmpty(name))
            {
                return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, "Invalid Name parameter");
            }

            _switchConfigs[id].Name = name;
            Console.WriteLine($"Switch {id} name set to: {name}");
            return CreateResponse(clientTransactionId);
        }
        catch (ArgumentException ex)
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, ex.Message);
        }
    }

    public virtual AlpacaResponse GetCanWrite(IQueryCollection query, IFormCollection? form = null)
    {
        try
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            int id = GetSwitchId(query, form);
            bool canWrite = _switchConfigs[id].CanWrite;
            return CreateResponse(clientTransactionId, canWrite);
        }
        catch (ArgumentException ex)
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, ex.Message);
        }
    }

    public virtual AlpacaResponse GetSwitchDescription(IQueryCollection query, IFormCollection? form = null)
    {
        try
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            int id = GetSwitchId(query, form);
            string description = _switchConfigs[id].Description;
            return CreateResponse(clientTransactionId, description);
        }
        catch (ArgumentException ex)
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, ex.Message);
        }
    }

    public virtual AlpacaResponse GetMinSwitchValue(IQueryCollection query, IFormCollection? form = null)
    {
        try
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            int id = GetSwitchId(query, form);
            double min = _switchConfigs[id].Min;
            return CreateResponse(clientTransactionId, min);
        }
        catch (ArgumentException ex)
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, ex.Message);
        }
    }

    public virtual AlpacaResponse GetMaxSwitchValue(IQueryCollection query, IFormCollection? form = null)
    {
        try
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            int id = GetSwitchId(query, form);
            double max = _switchConfigs[id].Max;
            return CreateResponse(clientTransactionId, max);
        }
        catch (ArgumentException ex)
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, ex.Message);
        }
    }

    public virtual AlpacaResponse GetSwitchStep(IQueryCollection query, IFormCollection? form = null)
    {
        try
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            int id = GetSwitchId(query, form);
            double step = _switchConfigs[id].Step;
            return CreateResponse(clientTransactionId, step);
        }
        catch (ArgumentException ex)
        {
            var (clientTransactionId, _) = ValidateCommonParameters(query, form);
            return CreateResponse(clientTransactionId, null, AlpacaErrorCodes.InvalidValue, ex.Message);
        }
    }

    // Internal methods that can be overridden for custom hardware implementations

    protected virtual double GetSwitchValueInternal(int id)
    {
        var pin = _hardwarePins[id];
        
        switch (pin)
        {
            case IGpioPin gpioPin:
                return gpioPin.GetValue();
            case IPwmPin pwmPin:
                return pwmPin.GetDutyCycle();
            case IAdcPin adcPin:
                return adcPin.ReadValue();
            default:
                return _switchValues[id];
        }
    }

    protected virtual void SetSwitchValueInternal(int id, double value)
    {
        if (!_switchConfigs[id].CanWrite)
        {
            throw new ArgumentException("Switch is read-only");
        }

        var pin = _hardwarePins[id];
        
        switch (pin)
        {
            case IGpioPin gpioPin:
                gpioPin.SetValue((int)value);
                break;
            case IPwmPin pwmPin:
                pwmPin.SetDutyCycle((int)value);
                break;
            default:
                Console.WriteLine($"Switch {id} value set to: {value}");
                break;
        }

        _switchValues[id] = value;
    }

    protected virtual bool GetSwitchInternal(int id)
    {
        return GetSwitchValueInternal(id) != 0;
    }

    protected virtual void SetSwitchInternal(int id, bool state)
    {
        SetSwitchValueInternal(id, state ? 1.0 : 0.0);
    }

    public override string GetSetupPage()
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <title>{Name} Setup</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 20px; background-color: rgb(249, 177, 59); }}
        .container {{ max-width: 800px; margin: 0 auto; background-color: white; padding: 20px; border-radius: 5px; }}
        h1, h2 {{ color: #333; text-align: center; }}
        table {{ width: 100%; border-collapse: collapse; margin-top: 20px; }}
        th, td {{ border: 1px solid #ddd; padding: 8px; text-align: left; }}
        th {{ background-color: #f2f2f2; }}
    </style>
</head>
<body>
    <div class=""container"">
        <h1>AlpacaDotNet {Name}</h1>
        <h2>Setup</h2>
        <p><strong>Device Type:</strong> {DeviceType}</p>
        <p><strong>Device Number:</strong> {DeviceNumber}</p>
        <p><strong>Unique ID:</strong> {UniqueId}</p>
        <p><strong>Number of Switches:</strong> {_switchConfigs.Count}</p>
        
        <h3>Switch Configuration</h3>
        <table>
            <tr>
                <th>ID</th>
                <th>Name</th>
                <th>Description</th>
                <th>Can Write</th>
                <th>Min</th>
                <th>Max</th>
                <th>Step</th>
                <th>Function</th>
            </tr>
            {string.Join("", _switchConfigs.Select((config, index) => $@"
            <tr>
                <td>{index}</td>
                <td>{config.Name}</td>
                <td>{config.Description}</td>
                <td>{config.CanWrite}</td>
                <td>{config.Min}</td>
                <td>{config.Max}</td>
                <td>{config.Step}</td>
                <td>{config.SwitchFunction}</td>
            </tr>"))}
        </table>
        
        <p><em>To modify switch configuration, edit the switch configuration JSON file and restart the server.</em></p>
    </div>
</body>
</html>";
    }
}