using BergByte.Scratch.UserRegistration.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnSive.Core.Helper.Extensions;
using SharpIpp;
using SharpIpp.Models;

namespace BergByte.Scratch.UserRegistration.Core.Services;

/// <summary>
/// Provides services for printing documents using the Internet Printing Protocol (IPP) via CUPS.
/// </summary>
public class PrintService : IAsyncDisposable
{
    private readonly ILogger<PrintService> _logger;
    private readonly IOptions<CupsOptions> _options;
    private readonly SharpIppClient _client;

    /// <summary>
    /// Initializes a new instance of the <see cref="PrintService"/> class.
    /// </summary>
    /// <param name="logger">The logger used for logging information and errors.</param>
    /// <param name="options">Configuration options for CUPS connection and printer details.</param>
    /// <param name="httpClient">The HTTP client used for communication with the CUPS server.</param>
    public PrintService(ILogger<PrintService> logger, IOptions<CupsOptions> options, HttpClient httpClient)
    {
        _logger = logger;
        _options = options;
        _client = new SharpIppClient(
            new Uri(options.Value.Uri.ThrowOnNullOrWhiteSpace()),
            httpClient);
    }
    /// <summary>
    /// Sends a file to the configured printer.
    /// </summary>
    /// <param name="path">The local file path of the document to be printed.</param>
    /// <returns>A task that represents the asynchronous print operation.</returns>
    /// <remarks>
    /// This method verifies the file exists before attempting to print. 
    /// Exceptions during the printing process are caught and logged.
    /// </remarks>
    public async Task Print(string path)
    {
        try
        {
            _logger.LogInformation("Printing file at {Path}", path);

            if (File.Exists(path) == false)
            {
                _logger.LogError("File {Path} does not exist", path);
                return;
            }

            await using var stream = File.Open(path, FileMode.Open);
            var request = new PrintJobRequest
            {
                PrinterUri = new Uri(_options.Value.PrinterUri.ThrowOnNullOrWhiteSpace()),
                Document = stream
            };

            var response = await _client.PrintJobAsync(request);
            _logger.LogInformation("Printing file {state}", response.JobState);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error printing file");
        }
    }

    /// <summary>
    /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources asynchronously.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_client is IAsyncDisposable clientAsyncDisposable)
            await clientAsyncDisposable.DisposeAsync();
        else
            _client.Dispose();
    }
}