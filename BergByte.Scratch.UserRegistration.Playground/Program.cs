using BergByte.Scratch.UserRegistration.Playground;

const string printer = "Brother_QL-560"; // your CUPS queue name

try
{
    var userName = "Dänschi";
    var emojis = new List<string> { "😊", "😁", "😍", "🥰", "🤩" };
    var className = "Mario";

    byte[] pngBytes = LabelRenderer.CreateLabel(
        userName: userName,
        emojis: emojis,
        className: className);

// save to file (later send to printer with `lp`)
    File.WriteAllBytes("/tmp/label.png", pngBytes);

}
catch (Exception e)
{
    Console.WriteLine(e);
}