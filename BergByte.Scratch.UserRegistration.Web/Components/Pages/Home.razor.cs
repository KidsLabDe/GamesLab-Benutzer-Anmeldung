using System.Diagnostics;
using BergByte.Scratch.UserRegistration.Core;
using Microsoft.JSInterop;

namespace BergByte.Scratch.UserRegistration.Web.Components.Pages;

public partial class Home
{
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (!firstRender)
            return;

        await JSRuntime.InvokeVoidAsync("startMatrixAnimation");
    }

    private string userName = "";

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
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
        }
    }
}