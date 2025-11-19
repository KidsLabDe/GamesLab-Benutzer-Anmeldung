using System.Diagnostics;

namespace BergByte.Scratch.UserRegistration.Playground;

public static class LabelPrinter
{
    public static void PrintLabel(string printerName, string labelText)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "lp",
            RedirectStandardInput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        // -d PRINTER   -> which CUPS printer/queue
        // -            -> lp reads the print data from stdin
        psi.ArgumentList.Add("-d");
        psi.ArgumentList.Add(printerName);
        psi.ArgumentList.Add("-");

        using var process = Process.Start(psi)!;
        process.StandardInput.Write(labelText);
        process.StandardInput.Flush();
        process.StandardInput.Close();
        process.WaitForExit();
    }
}