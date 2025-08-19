namespace AlpacaDotNet.Hardware;

/// <summary>
/// Hardware abstraction interface for GPIO pins
/// </summary>
public interface IGpioPin
{
    int PinNumber { get; }
    void SetValue(int value);
    int GetValue();
}

/// <summary>
/// Hardware abstraction interface for PWM pins
/// </summary>
public interface IPwmPin
{
    int PinNumber { get; }
    int Frequency { get; set; }
    void SetDutyCycle(int value);
    int GetDutyCycle();
}

/// <summary>
/// Hardware abstraction interface for ADC pins
/// </summary>
public interface IAdcPin
{
    int PinNumber { get; }
    int ReadValue();
}

/// <summary>
/// Stub implementation of GPIO pin for demonstration
/// </summary>
public class StubGpioPin : IGpioPin
{
    private int _value;

    public int PinNumber { get; }

    public StubGpioPin(int pinNumber, int initialValue = 0)
    {
        PinNumber = pinNumber;
        _value = initialValue;
        Console.WriteLine($"[STUB] GPIO Pin {pinNumber} initialized with value {initialValue}");
    }

    public void SetValue(int value)
    {
        _value = value;
        Console.WriteLine($"[STUB] GPIO Pin {PinNumber} set to {value}");
    }

    public int GetValue()
    {
        Console.WriteLine($"[STUB] GPIO Pin {PinNumber} read value {_value}");
        return _value;
    }
}

/// <summary>
/// Stub implementation of PWM pin for demonstration
/// </summary>
public class StubPwmPin : IPwmPin
{
    private int _dutyCycle;

    public int PinNumber { get; }
    public int Frequency { get; set; }

    public StubPwmPin(int pinNumber, int frequency = 1000, int initialDutyCycle = 0)
    {
        PinNumber = pinNumber;
        Frequency = frequency;
        _dutyCycle = initialDutyCycle;
        Console.WriteLine($"[STUB] PWM Pin {pinNumber} initialized with frequency {frequency}Hz, duty cycle {initialDutyCycle}");
    }

    public void SetDutyCycle(int value)
    {
        _dutyCycle = value;
        Console.WriteLine($"[STUB] PWM Pin {PinNumber} duty cycle set to {value}");
    }

    public int GetDutyCycle()
    {
        Console.WriteLine($"[STUB] PWM Pin {PinNumber} duty cycle read as {_dutyCycle}");
        return _dutyCycle;
    }
}

/// <summary>
/// Stub implementation of ADC pin for demonstration
/// </summary>
public class StubAdcPin : IAdcPin
{
    private readonly Random _random = new();

    public int PinNumber { get; }

    public StubAdcPin(int pinNumber)
    {
        PinNumber = pinNumber;
        Console.WriteLine($"[STUB] ADC Pin {pinNumber} initialized");
    }

    public int ReadValue()
    {
        // Return a random value to simulate sensor reading
        var value = _random.Next(0, 65536);
        Console.WriteLine($"[STUB] ADC Pin {PinNumber} read value {value}");
        return value;
    }
}