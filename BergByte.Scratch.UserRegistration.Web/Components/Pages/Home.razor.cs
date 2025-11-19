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

    [Inject] private PrintService PrintService { get; set; } = null!;
    [Inject] private ILogger<Home> Logger { get; set; } = null!;
    [Inject] private BrotherRasterService RasterService { get; set; } = null!; // Inject new service


    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (!firstRender)
            return;

        await JSRuntime.InvokeVoidAsync("startMatrixAnimation");
    }

    private async Task OnSubmitAsync()
    {
        const string printer = "Brother_QL-560"; // your CUPS queue name

        try
        {
            var emojis = new List<string> { "😊", "😁", "😍", "🥰", "🤩" };
            var className = "Mario";

            var pngBytes = LabelRenderer.CreateLabel(
                emojis: emojis,
                className: className);

            // save to file (later send to printer with `lp`)
            var guid = Guid.NewGuid();
            var fileName = $"/tmp/label_{guid}.png";
            await File.WriteAllBytesAsync(fileName, pngBytes);
            
            await RasterService.PrintImageDirectAsync(fileName);
            //await PrintService.Print(fileName);
            //Process.Start("lp", $"-d {printer} /tmp/label.png");
            File.Delete(fileName);
            return;
            // Create Nameplate
            var nameplateBytes = LabelRenderer.CreateNameplate(userName);
            guid = Guid.NewGuid();
            fileName = $"/tmp/nameplate_{guid}.png";
            await File.WriteAllBytesAsync(fileName, nameplateBytes);
            await PrintService.Print(fileName);
            //Process.Start("lp", $"-d {printer} /tmp/nameplate.png");
            File.Delete(fileName);

            _message = $"IDENTITY VERIFIED: {userName}";
            _isSuccess = true;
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
}