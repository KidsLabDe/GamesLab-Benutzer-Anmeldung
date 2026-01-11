namespace BergByte.Scratch.UserRegistration.Core.Models;

public class WledConfig
{
    public bool IsEnabled { get; set; } = true;
    public string IpAddress { get; set; } = string.Empty;
    public int SuccessPreset { get; set; } = 2;
    public int DefaultPreset { get; set; } = 1;
    public int DurationMs { get; set; } = 1000;
}
