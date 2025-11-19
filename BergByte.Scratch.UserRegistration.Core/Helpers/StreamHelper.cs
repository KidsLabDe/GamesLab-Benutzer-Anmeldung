namespace BergByte.Scratch.UserRegistration.Core.Helpers;

public static class StreamHelper
{
    // Source - https://stackoverflow.com/a
    // Posted by Cameron MacFarland, modified by community. See post 'Timeline' for change history
    // Retrieved 2025-11-19, License - CC BY-SA 3.0
    public static Stream GenerateStreamFromString(string s)
    {
        var stream = new MemoryStream();
        var writer = new StreamWriter(stream);
        writer.Write(s);
        writer.Flush();
        stream.Position = 0;
        return stream;
    }
}