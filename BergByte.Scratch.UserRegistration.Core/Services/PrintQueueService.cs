using System.Threading;
using Microsoft.Extensions.Logging;

namespace BergByte.Scratch.UserRegistration.Core.Services;

public enum QueueStatus
{
    Waiting,
    Printing,
    Completed,
    Failed
}

public sealed record QueueUpdate(QueueStatus Status, int JobsAhead);

public sealed record PrintJobResult(bool Success, string? ErrorMessage = null);

/// <summary>
/// Serializes access to the physical printer so multiple input devices can share it safely.
/// Reports queue position so callers can surface feedback to users.
/// </summary>
public class PrintQueueService
{
    private readonly ILogger<PrintQueueService> _logger;
    private readonly SemaphoreSlim _printerLock = new(1, 1);
    private int _queueDepth;

    public PrintQueueService(ILogger<PrintQueueService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Enqueue a print operation. Only one operation is executed at a time.
    /// </summary>
    /// <param name="printOperation">Operation that performs the actual print.</param>
    /// <param name="progress">Optional progress reporter to surface queue status.</param>
    /// <param name="cancellationToken">Token to cancel waiting for the printer.</param>
    public async Task<PrintJobResult> EnqueueAsync(
        Func<Task> printOperation,
        IProgress<QueueUpdate>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var ahead = Interlocked.Increment(ref _queueDepth) - 1;
        progress?.Report(new QueueUpdate(QueueStatus.Waiting, ahead));

        var lockTaken = false;
        try
        {
            await _printerLock.WaitAsync(cancellationToken);
            lockTaken = true;

            progress?.Report(new QueueUpdate(QueueStatus.Printing, 0));
            await printOperation();
            progress?.Report(new QueueUpdate(QueueStatus.Completed, 0));

            return new PrintJobResult(true);
        }
        catch (OperationCanceledException)
        {
            progress?.Report(new QueueUpdate(QueueStatus.Failed, ahead));
            return new PrintJobResult(false, "Printing was cancelled.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing queued print job");
            progress?.Report(new QueueUpdate(QueueStatus.Failed, ahead));
            return new PrintJobResult(false, ex.Message);
        }
        finally
        {
            Interlocked.Decrement(ref _queueDepth);

            if (lockTaken)
                _printerLock.Release();
        }
    }
}
