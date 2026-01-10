namespace BergByte.Scratch.UserRegistration.Core.Services;

public interface IProfanityFilter
{
    bool ContainsProfanity(string text);
}

public class ProfanityFilter : IProfanityFilter
{
    private readonly HashSet<string> _badWords;

    public ProfanityFilter()
    {
        var words = new List<string>();
        var filePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "profanity_words.txt");
        
        if (File.Exists(filePath))
        {
            words.AddRange(File.ReadAllLines(filePath)
                .Select(line => line.Trim())
                .Where(line => !string.IsNullOrWhiteSpace(line)));
        }
        else
        {
            // Fallback if file is missing
            words.AddRange(new[] { "penis", "hitler", "nazi" });
        }

        _badWords = new HashSet<string>(words, StringComparer.OrdinalIgnoreCase);
    }

    public bool ContainsProfanity(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var tokens = text.Split(new[] { ' ', '.', ',', '!', '?', ';', ':', '-', '_', '*' }, StringSplitOptions.RemoveEmptyEntries);

        foreach (var token in tokens)
        {
            if (_badWords.Contains(token))
                return true;
        }
        
        // Also check if any bad word is contained as a substring for simple cases (like Hitler123)
        // Note: This can lead to false positives (e.g., "Assistance" contains "Ass")
        // But for this specific use case (names for kids 10-16), it's probably better to be a bit stricter
        // and we only have a very short list of very bad words.
        
        var lowerText = text.ToLowerInvariant();
        foreach (var badWord in _badWords)
        {
            if (lowerText.Contains(badWord.ToLowerInvariant()))
            {
                // To avoid false positives for very short words like "ass", 
                // we could add a length check or only do this for specific words.
                if (badWord.Length > 3 || tokens.Any(t => t.Equals(badWord, StringComparison.OrdinalIgnoreCase)))
                {
                   return true;
                }
            }
        }

        return false;
    }
}
