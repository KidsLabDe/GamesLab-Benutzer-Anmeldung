using BergByte.Scratch.UserRegistration.Core.Helpers;
using BergByte.Scratch.UserRegistration.Core.Models;
using BergByte.Scratch.UserRegistration.Core.Services;
using BergByte.Scratch.UserRegistration.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace BergByte.Scratch.UserRegistration.Web.Components.Pages;

public partial class Home : IAsyncDisposable
{
    private const int MentorModeClickThreshold = 7;
    private const int MaxFileUploadSizeMb = 10;

    private static readonly string[] KeyboardRow1 = ["Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P"];
    private static readonly string[] KeyboardRow2 = ["A", "S", "D", "F", "G", "H", "J", "K", "L"];
    private static readonly string[] KeyboardRow3 = ["Z", "X", "C", "V", "B", "N", "M", "-", "'"];
    private static readonly TimeSpan InputDebounceWindow = TimeSpan.FromMilliseconds(150);

    private string _userName = string.Empty;
    private string? _message;
    private bool _isSuccess;
    private bool _isMentorMode;
    private int _headerClickCount;
    private bool _isCapsLockActive;
    private bool _isShiftActive;
    private DateTime _lastInputAt = DateTime.MinValue;
    private bool _isSubmitting;
    private int _printCount = 1;
    private byte[]? _uploadedPngBytes;
    private string? _uploadedFileName;
    private bool _isCoarsePointer;
    private DotNetObjectReference<Home>? _dotNetReference;
    private IJSObjectReference? _jsModule;
    private IReadOnlyList<ScratchClass> _classes = [];
    private string? _selectedClassId;

    [Inject] private ILogger<Home> Logger { get; set; } = null!;
    [Inject] private BrotherRasterService RasterService { get; set; } = null!;
    [Inject] private PrintQueueService PrintQueue { get; set; } = null!;
    [Inject] private IScratchClient ScratchClient { get; set; } = null!;
    [Inject] private IWledService WledService { get; set; } = null!;
    [Inject] private IClassSelectionService ClassSelectionService { get; set; } = null!;
    [Inject] private LabelRenderer LabelRenderer { get; set; } = null!;
    [Inject] private IProfanityFilter ProfanityFilter { get; set; } = null!;
    [Inject] private IConfiguration Configuration { get; set; } = null!;
    [Inject] private IJSRuntime JSRuntime { get; set; } = null!;

    protected override async Task OnInitializedAsync()
    {
        _classes = await ScratchClient.GetKlassenAsync();
        _selectedClassId = ClassSelectionService.SelectedClass?.Id ?? _classes.FirstOrDefault()?.Id;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
            return;

        _jsModule = await JSRuntime.InvokeAsync<IJSObjectReference>("import", "./Components/Pages/Home.razor.js");
        _isCoarsePointer = await _jsModule.InvokeAsync<bool>("isCoarsePointer");
        _dotNetReference = DotNetObjectReference.Create(this);
        await _jsModule.InvokeVoidAsync("watchCoarsePointer", _dotNetReference);
        StateHasChanged();
        await _jsModule.InvokeVoidAsync("startMatrixAnimation");
    }

    private void OnCommitClass()
    {
        var selectedClass = _classes.FirstOrDefault(k => k.Id == _selectedClassId);
        if (selectedClass is not null)
        {
            ClassSelectionService.SelectClass(selectedClass);
        }
    }

    private async Task OnSubmitNameplateAsync() =>
        await PrintHandlerAsync(async () =>
        {
            var nameplateBytes = LabelRenderer.CreateNameplate(_userName);
            await HandlePrintQueueProgressAsync(nameplateBytes);
        });

    private async Task OnSubmitAsync() =>
        await PrintHandlerAsync(async () =>
        {
            if (!ValidateInput(out var classId))
                return;

            _message = "Requesting Access...";
            _isSuccess = true;
            await InvokeAsync(StateHasChanged);

            var response = await ScratchClient.RegisterStudentAsync(classId!, _userName);
            if (response is null)
            {
                SetErrorMessage("REGISTRATION FAILED");
                return;
            }

            var emojis = response.EmojiCode.EnumerateRunes().Select(r => r.ToString()).ToList();
            var className = ClassSelectionService.SelectedClass?.Name ?? "Scratch";
            var baseUrl = Configuration["ScratchApi:BaseUrl"];

            Logger.LogDebug("Creating labels for user '{UserName}' with {EmojiCount} emojis", _userName, emojis.Count);
            var pngBytes = LabelRenderer.CreateLabel(emojis: emojis, className: className, userName: _userName,
                baseUrl: baseUrl);
            var nameplateBytes = LabelRenderer.CreateNameplate(_userName);

            await HandlePrintQueueProgressAsync(nameplateBytes, pngBytes);
        });

    private async Task OnFileChangeAsync(InputFileChangeEventArgs e)
    {
        var file = e.File;
        if (file.ContentType != "image/png")
        {
            SetErrorMessage("ONLY PNG ALLOWED");
            return;
        }

        try
        {
            const long maxFileSize = MaxFileUploadSizeMb * 1024 * 1024;
            await using var stream = file.OpenReadStream(maxAllowedSize: maxFileSize);
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var rawBytes = ms.ToArray();
            _uploadedPngBytes = LabelRenderer.ProcessUploadedImage(rawBytes);
            _uploadedFileName = file.Name;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to upload PNG");
            SetErrorMessage("UPLOAD FAILED");
        }
    }

    private async Task OnPrintUploadedPngAsync()
    {
        if (_uploadedPngBytes is null)
        {
            SetErrorMessage("NO FILE UPLOADED");
            return;
        }

        await PrintHandlerAsync(async () =>
        {
            for (var i = 0; i < _printCount; i++)
            {
                Logger.LogInformation("Printing uploaded PNG {FileName} (copy {Current}/{Total})", _uploadedFileName,
                    i + 1, _printCount);
                await PrintLabelAsync(_uploadedPngBytes);
            }
        });
    }

    private async Task PrintHandlerAsync(Func<Task> printAction)
    {
        if (_isSubmitting)
            return;

        _isSubmitting = true;

        try
        {
            await printAction();
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Error printing label");
            SetErrorMessage("SYSTEM FAILURE");
        }
        finally
        {
            await InvokeAsync(StateHasChanged);
            await Task.Delay(3000);

             if (_isSuccess)
                _userName = string.Empty;

            _message = null;
            _isSuccess = false;

            await InvokeAsync(StateHasChanged);

            if (_jsModule is not null)
                await _jsModule.InvokeVoidAsync("startMatrixAnimation");

            _isSubmitting = false;
        }
    }

    private async Task HandlePrintQueueProgressAsync(byte[] nameplateBytes, byte[]? pngBytes = null)
    {
        var queueProgress = new Progress<QueueUpdate>(update =>
        {
            _ = InvokeAsync(() =>
            {
                _message = update.Status switch
                {
                    QueueStatus.Waiting => update.JobsAhead > 0
                        ? $"Warteschlange: {update.JobsAhead} vor dir"
                        : "Du bist als Nächstes dran.",
                    QueueStatus.Printing => "Deine Labels werden jetzt gedruckt...",
                    _ => _message
                };
                _isSuccess = true;
                StateHasChanged();
            });
        });

        var result = await PrintQueue.EnqueueAsync(async () =>
        {
            if (pngBytes is not null)
                await PrintLabelAsync(pngBytes);

            await PrintLabelAsync(nameplateBytes);
        }, queueProgress);

        if (result.Success)
        {
            _message = $"IDENTITY VERIFIED: {_userName}";
            _isSuccess = true;
            _ = WledService.TriggerAccessGrantedAsync();
        }
        else
        {
            SetErrorMessage("SYSTEM FAILURE");
            Logger.LogError("Queued print failed: {Message}", result.ErrorMessage);
        }
    }

    private bool ValidateInput(out string? classId)
    {
        classId = ClassSelectionService.SelectedClass?.Id;

        if (string.IsNullOrWhiteSpace(_userName))
        {
            SetErrorMessage("VORNAME FEHLT");
            return false;
        }

        if (!_isMentorMode && ProfanityFilter.ContainsProfanity(_userName))
        {
            SetErrorMessage("NAME NICHT ERLAUBT");
            _userName = string.Empty;
            return false;
        }

        if (string.IsNullOrEmpty(classId))
        {
            SetErrorMessage("KLASSE FEHLT");
            return false;
        }

        return true;
    }

    private void SetErrorMessage(string message)
    {
        _message = message;
        _isSuccess = false;
    }

    private string GetDisplayKey(string key) => TransformKey(key);

    private void AppendText(string value)
    {
        if (ShouldThrottleInput())
            return;

        _userName += TransformKey(value);

        if (_isShiftActive)
            _isShiftActive = false;
    }

    private void Backspace()
    {
        if (ShouldThrottleInput() || string.IsNullOrEmpty(_userName))
            return;

        _userName = _userName[..^1];
    }

    private void ClearInput()
    {
        _userName = string.Empty;
        _lastInputAt = DateTime.MinValue;
    }

    private void ToggleShift() => _isShiftActive = !_isShiftActive;

    private void ToggleCapsLock() => _isCapsLockActive = !_isCapsLockActive;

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
        if (_headerClickCount >= MentorModeClickThreshold)
        {
            _isMentorMode = true;
            _headerClickCount = 0;
            Logger.LogInformation("Mentor mode activated");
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

        if (now - _lastInputAt < InputDebounceWindow)
            return true;

        _lastInputAt = now;
        return false;
    }

    [JSInvokable]
    public void UpdateCoarsePointer(bool isCoarse)
    {
        _isCoarsePointer = isCoarse;
        StateHasChanged();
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
            Logger.LogError(ex, "Failed to print label");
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
                throw;
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            _dotNetReference?.Dispose();
            if (_jsModule is not null)
                await _jsModule.DisposeAsync();
        }
        catch (Exception e)
        {
            Logger.LogDebug(e, "Could not dispose Home.razor");
        }
    }
}