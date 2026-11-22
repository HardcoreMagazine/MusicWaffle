namespace MusicWaffle.Plugins.Models;

/// <summary>
/// A number box. The value is a double
/// </summary>
public sealed record NumberSetting : ValueSetting
{
    public double Default { get; init; }
    public double Minimum { get; init; } = double.MinValue;
    public double Maximum { get; init; } = double.MaxValue;
    public double Step { get; init; } = 1d;
    
    /// <summary>
    /// Digits after the decimal point
    /// </summary>
    public int Decimals { get; init; }
}
