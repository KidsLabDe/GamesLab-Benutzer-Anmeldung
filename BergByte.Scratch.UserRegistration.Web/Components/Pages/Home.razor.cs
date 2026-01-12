using BergByte.Scratch.UserRegistration.Core.Helpers;
using BergByte.Scratch.UserRegistration.Core.Models;
using BergByte.Scratch.UserRegistration.Core.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using BergByte.Scratch.UserRegistration.Web.Services;

namespace BergByte.Scratch.UserRegistration.Web.Components.Pages;

public partial class Home
{
    private string userName = "";
    private string? _message;
    private bool _isSuccess;
    private bool _isMentorMode;
    private int _headerClickCount;
    private readonly string[] _keyboardRow1 = ["Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P"];
    private readonly string[] _keyboardRow2 = ["A", "S", "D", "F", "G", "H", "J", "K", "L"];
    private readonly string[] _keyboardRow3 = ["Z", "X", "C", "V", "B", "N", "M", "-", "'"];
    private readonly TimeSpan _inputDebounceWindow = TimeSpan.FromMilliseconds(150);
    private bool _isCapsLockActive;
    private bool _isShiftActive;
    private DateTime _lastInputAt = DateTime.MinValue;
    private bool _isSubmitting;
    private int _printCount = 1;
    private byte[]? _uploadedPngBytes;
    private string? _uploadedFileName;

    [Inject] private ILogger<Home> Logger { get; set; } = null!;
    [Inject] private BrotherRasterService RasterService { get; set; } = null!;
    [Inject] private PrintQueueService PrintQueue { get; set; } = null!;
    [Inject] private IScratchClient ScratchClient { get; set; } = null!;
    [Inject] private IWledService WledService { get; set; } = null!;
    [Inject] private IClassSelectionService ClassSelectionService { get; set; } = null!;
    [Inject] private LabelRenderer LabelRenderer { get; set; } = null!;
    [Inject] private IProfanityFilter ProfanityFilter { get; set; } = null!;
    [Inject] private IConfiguration Configuration { get; set; } = null!;

    private IReadOnlyList<ScratchClass> _klassen = [];
    private string? _selectedKlassenId;

    protected override async Task OnInitializedAsync()
    {
        _klassen = await ScratchClient.GetKlassenAsync();
        _selectedKlassenId = ClassSelectionService.SelectedClass?.Id ?? _klassen.FirstOrDefault()?.Id;
    }

    private void OnCommitClass()
    {
        var selectedClass = _klassen.FirstOrDefault(k => k.Id == _selectedKlassenId);
        if (selectedClass != null)
        {
            ClassSelectionService.SelectClass(selectedClass);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (!firstRender)
            return;

        await JSRuntime.InvokeVoidAsync("startMatrixAnimation");
    }

    private async Task OnSubmitNameplateAsync() =>
        await PrintHandler(async () =>
        {
            var nameplateBytes = LabelRenderer.CreateNameplate(userName);
            await HandlePrintQueueProgress(nameplateBytes);
        });

    private async Task OnSubmitAsync() =>
        await PrintHandler(async () =>
        {
            var klassenId = ClassSelectionService.SelectedClass?.Id;
            if (string.IsNullOrWhiteSpace(userName))
            {
                _message = "VORNAME FEHLT";
                _isSuccess = false;
                return;
            }

            if (!_isMentorMode && ProfanityFilter.ContainsProfanity(userName))
            {
                _message = "NAME NICHT ERLAUBT";
                userName = "";
                _isSuccess = false;
                return;
            }

            if (string.IsNullOrEmpty(klassenId))
            {
                _message = "KLASSE FEHLT";
                _isSuccess = false;
                return;
            }

            var response = await ScratchClient.RegisterStudentAsync(klassenId, userName);
            if (response == null)
            {
                _message = "REGISTRATION FAILED";
                _isSuccess = false;
                return;
            }

            var emojis = response.EmojiCode.EnumerateRunes().Select(r => r.ToString()).ToList();
            var className = ClassSelectionService.SelectedClass?.Name ?? "Scratch";
            var baseUrl = Configuration["ScratchApi:BaseUrl"];

            Logger.LogDebug("Creating labels for user '{UserName}' with {EmojiCount} emojis", userName, emojis.Count);
            var pngBytes = LabelRenderer.CreateLabel(emojis: emojis, className: className, userName: userName, baseUrl: baseUrl);
            var nameplateBytes = LabelRenderer.CreateNameplate(userName);

            await HandlePrintQueueProgress(nameplateBytes, pngBytes);
        });

    private async Task OnFileChange(InputFileChangeEventArgs e)
    {
        var file = e.File;
        if (file.ContentType != "image/png")
        {
            _message = "ONLY PNG ALLOWED";
            _isSuccess = false;
            return;
        }

        try
        {
            using var stream = file.OpenReadStream(maxAllowedSize: 10 * 1024 * 1024); // 10MB limit
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var rawBytes = ms.ToArray();
            _uploadedPngBytes = LabelRenderer.ProcessUploadedImage(rawBytes);
            _uploadedFileName = file.Name;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to upload PNG");
            _message = "UPLOAD FAILED";
            _isSuccess = false;
        }
    }

    private async Task OnPrintUploadedPngAsync()
    {
        if (_uploadedPngBytes == null)
        {
            _message = "NO FILE UPLOADED";
            _isSuccess = false;
            return;
        }

        await PrintHandler(async () =>
        {
            for (int i = 0; i < _printCount; i++)
            {
                Logger.LogInformation("Printing uploaded PNG {FileName} (copy {Current}/{Total})", _uploadedFileName, i + 1, _printCount);
                await PrintLabelAsync(_uploadedPngBytes);
            }
        });
    }

    private async Task PrintHandler(Func<Task> printAction)
    {
        if (_isSubmitting)
            return;

        _isSubmitting = true;

        try
        {
            await printAction().ConfigureAwait(false);
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Error printing label");
            _message = "SYSTEM FAILURE";
            _isSuccess = false;
        }
        finally
        {
            await InvokeAsync(StateHasChanged);
            await Task.Delay(3000);

            _message = null;
            if (_isSuccess) userName = "";
            await InvokeAsync(StateHasChanged);

            await JSRuntime.InvokeVoidAsync("startMatrixAnimation");
            _isSubmitting = false;
        }
    }

    private async Task HandlePrintQueueProgress(byte[] nameplateBytes, byte[]? pngBytes = null)
    {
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

        var result = await PrintQueue.EnqueueAsync(async () =>
        {
            if (pngBytes != null)
                await PrintLabelAsync(pngBytes);

            await PrintLabelAsync(nameplateBytes);
        }, queueProgress);

        if (result.Success)
        {
            _message = $"IDENTITY VERIFIED: {userName}";
            _isSuccess = true;
            _ = WledService.TriggerAccessGrantedAsync();
        }
        else
        {
            _message = "SYSTEM FAILURE";
            _isSuccess = false;
            Logger.LogError("Queued print failed: {Message}", result.ErrorMessage);
        }
    }

    private string GetDisplayKey(string key) => TransformKey(key);

    private void AppendText(string value)
    {
        if (ShouldThrottleInput())
            return;

        userName += TransformKey(value);

        if (_isShiftActive)
            _isShiftActive = false;
    }

    private void Backspace()
    {
        if (ShouldThrottleInput())
            return;

        if (string.IsNullOrEmpty(userName))
            return;

        userName = userName[..^1];
    }

    private void ClearInput()
    {
        userName = "";
        _lastInputAt = DateTime.MinValue;
    }

    private void ToggleShift()
    {
        _isShiftActive = !_isShiftActive;
    }

    private void ToggleCapsLock()
    {
        _isCapsLockActive = !_isCapsLockActive;
    }

    private void ExitMentorMode()
    {
        _isMentorMode = false;
        _headerClickCount = 0;
    }

    private void OnHeaderClick()
    {
        if (_isMentorMode)
            return;

        _headerClickCount++;
        if (_headerClickCount >= 7)
        {
            _isMentorMode = !_isMentorMode;
            _headerClickCount = 0;
            if (_isMentorMode)
            {
                Logger.LogInformation("Mentor mode (nameplate only) activated");
            }
        }
    }

    private string TransformKey(string key)
    {
        if (string.IsNullOrEmpty(key))
            return key;

        if (char.IsLetter(key[0]))
        {
            var useUpperCase = _isCapsLockActive ^ _isShiftActive;
            return useUpperCase ? key.ToUpperInvariant() : key.ToLowerInvariant();
        }

        return key;
    }

    private bool ShouldThrottleInput()
    {
        var now = DateTime.UtcNow;

        if (now - _lastInputAt < _inputDebounceWindow)
            return true;

        _lastInputAt = now;
        return false;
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
            Logger.LogError(ex, "Direct print failed");
            throw;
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