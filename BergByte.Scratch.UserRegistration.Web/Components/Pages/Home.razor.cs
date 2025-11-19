using System.Diagnostics;
using BergByte.Scratch.UserRegistration.Core;
using Microsoft.JSInterop;

namespace BergByte.Scratch.UserRegistration.Web.Components.Pages;

public partial class Home
{
    private string userName = "";
    private string? _message;
    private bool _isSuccess;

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
            await File.WriteAllBytesAsync("/tmp/label.png", pngBytes);
            Process.Start("lp", $"-d {printer} /tmp/label.png");

            // Create Nameplate
            var nameplateBytes = LabelRenderer.CreateNameplate(userName);
            await File.WriteAllBytesAsync("/tmp/nameplate.png", nameplateBytes);
            Process.Start("lp", $"-d {printer} /tmp/nameplate.png");

            _message = $"IDENTITY VERIFIED: {userName}";
            _isSuccess = true;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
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