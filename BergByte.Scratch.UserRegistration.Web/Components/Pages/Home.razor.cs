using BergByte.Scratch.UserRegistration.Core.Helpers;
using BergByte.Scratch.UserRegistration.Core.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BergByte.Scratch.UserRegistration.Web.Components.Pages;

public partial class Home
{
    private string userName = "";
    private string? _message;
    private bool _isSuccess;

    [Inject] private ILogger<Home> Logger { get; set; } = null!;
    [Inject] private BrotherRasterService RasterService { get; set; } = null!;
    [Inject] private PrintService PrintService { get; set; } = null!;
    [Inject] private PrintQueueService PrintQueue { get; set; } = null!;


    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (!firstRender)
            return;

        await JSRuntime.InvokeVoidAsync("startMatrixAnimation");
    }

    private async Task OnSubmitAsync()
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            _message = "BENUTZERNAME FEHLT";
            _isSuccess = false;
            StateHasChanged();
            return;
        }

        try
        {
            var emojis = new List<string> { "😊", "😁", "😍", "🥰", "🤩" };
            var className = "Mario";

            var pngBytes = LabelRenderer.CreateLabel(emojis: emojis, className: className);

            var queueProgress = new Progress<QueueUpdate>(update =>
            {
                _ = InvokeAsync(() =>
                {
                    switch (update.Status)
                    {
                        case QueueStatus.Waiting:
                            _message = update.JobsAhead > 0
                                ? $"Drucker belegt. Warteschlange: {update.JobsAhead} vor dir."
                                : "Du bist als Nächstes dran.";
                            _isSuccess = true;
                            break;
                        case QueueStatus.Printing:
                            _message = "Deine Labels werden jetzt gedruckt...";
                            _isSuccess = true;
                            break;
                    }

                    StateHasChanged();
                });
            });

            var result = await PrintQueue.EnqueueAsync(() => PrintLabelAsync(pngBytes), queueProgress);

            if (result.Success)
            {
                _message = $"IDENTITY VERIFIED: {userName}";
                _isSuccess = true;
            }
            else
            {
                _message = "SYSTEM FAILURE";
                _isSuccess = false;
                Logger.LogError("Queued print failed: {Message}", result.ErrorMessage);
            }
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Error printing label");
            _message = "SYSTEM FAILURE";
            _isSuccess = false;
        }

        StateHasChanged();
        await Task.Delay(10000);

        _message = null;
        if (_isSuccess) userName = "";
        StateHasChanged();

        await JSRuntime.InvokeVoidAsync("startMatrixAnimation");
    }

    private async Task PrintLabelAsync(byte[] pngBytes)
    {
        var fileName = $"/tmp/label_{Guid.NewGuid():N}.png";
        await File.WriteAllBytesAsync(fileName, pngBytes);

        try
        {
            await RasterService.PrintImageDirectAsync(fileName);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Direct print failed, falling back to CUPS");
            await PrintService.Print(fileName);
        }
        finally
        {
            try
            {
                if (File.Exists(fileName))
                    File.Delete(fileName);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Failed to clean up temp print file {File}", fileName);
            }
        }
    }
}
