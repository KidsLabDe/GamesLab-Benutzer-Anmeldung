using BergByte.Scratch.UserRegistration.Core.Services;
using Xunit;

namespace BergByte.Scratch.UserRegistration.Tests;

public class ProfanityFilterTests
{
    private readonly ProfanityFilter _filter = new();

    [Theory]
    [InlineData("Hitler", true)]
    [InlineData("Penis", true)]
    [InlineData("fuck", true)]
    [InlineData("scheiße", true)]
    [InlineData("hitler123", true)]
    [InlineData("I am a nazi", true)]
    [InlineData("SomeTextWithPenisInIt", true)]
    [InlineData("4sshole", true)]
    [InlineData("4ssh0le", true)]
    [InlineData("sh1t", true)]
    [InlineData("h1tler", true)]
    [InlineData("Max", false)]
    [InlineData("Moritz", false)]
    [InlineData("Assistance", false)] // Should not be flagged despite "Ass"
    [InlineData("Class", false)] // Should not be flagged despite "ass"
    public void ContainsProfanity_ShouldIdentifyBadWords(string text, bool expected)
    {
        var result = _filter.ContainsProfanity(text);
        Assert.Equal(expected, result);
    }
}
