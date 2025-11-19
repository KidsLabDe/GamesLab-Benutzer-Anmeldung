using System.Diagnostics;
using BergByte.Scratch.UserRegistration.Playground;

const string printer = "Brother_QL-560"; // your CUPS queue name

try
{
    var userName = "Daniel";
    var emojis = new List<string> { "😊", "😁", "😍", "🥰", "🤩" };
    var className = "Mario";

    var pngBytes = LabelRenderer.CreateLabel(
        emojis: emojis,
        className: className);
  
    // save to file (later send to printer with `lp`)
    File.WriteAllBytes("/tmp/label.png", pngBytes);
    Process.Start("lp", $"-d {printer} /tmp/label.png");

    // Create Nameplate
    var nameplateBytes = LabelRenderer.CreateNameplate(userName);
    File.WriteAllBytes("/tmp/nameplate.png", nameplateBytes);
    Process.Start("lp", $"-d {printer} /tmp/nameplate.png");
}
catch (Exception e)
{
    Console.WriteLine(e);
}