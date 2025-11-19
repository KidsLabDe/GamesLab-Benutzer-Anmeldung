namespace BergByte.Scratch.UserRegistration.Core.Models;

/// <summary>
/// Configuration options for connecting to a CUPS printing service.
/// </summary>
public class CupsOptions
{
    /// <summary>
    /// Gets or sets the base URI of the CUPS server.
    /// </summary>
    public string Uri { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the specific URI of the printer target.
    /// </summary>
    public string PrinterUri { get; set; } = string.Empty;
}