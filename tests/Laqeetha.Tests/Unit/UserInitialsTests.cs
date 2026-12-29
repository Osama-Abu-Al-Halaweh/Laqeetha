using Laqeetha.Web.Business.Services;

namespace Laqeetha.Tests.Unit;

// LAQ-86: the initials in the round button of the navigation bar.
public class UserInitialsTests
{
    private const string Email = "user@ppu.edu";

    [Theory]
    [InlineData("Osama", "Abu Al-Halaweh", "OA")]
    [InlineData("osama", "abu al-halaweh", "OA")]           // lower case
    [InlineData("  Omar ", "\tKhamaiseh", "OK")]             // extra spaces
    [InlineData("Osama", "", "O")]                          // empty last name
    [InlineData("Osama", "   ", "O")]
    [InlineData("Osama", null, "O")]
    [InlineData("", "Khamaiseh", "K")]
    public void Names_GiveTheFirstCharactersInUpperCase(string? firstName, string? lastName, string expected)
    {
        Assert.Equal(expected, UserInitials.From(firstName, lastName, Email));
    }

    // Two Arabic letters get an invisible character (U+200C) between them, so they do not join.
    [Fact]
    public void ArabicNames_DoNotJoin()
    {
        Assert.Equal("م\u200Cن", UserInitials.From("مصطفى", "نتشة", Email));
    }

    [Fact]
    public void ArabicAndEnglishName_NeedNoSeparator()
    {
        Assert.Equal("مN", UserInitials.From("مصطفى", "Natsheh", Email));
    }

    // Some characters need two UTF-16 units. Half of a character must never be shown.
    [Theory]
    [InlineData("\U00020BB7野", "Saleh", "\U00020BB7S")]
    [InlineData("\U0001F600", "\U0001F680x", "\U0001F600\U0001F680")]
    public void CharacterWithTwoUnits_IsNotCut(string firstName, string lastName, string expected)
    {
        Assert.Equal(expected, UserInitials.From(firstName, lastName, Email));
    }

    // A login cookie from before LAQ-86 has no names.
    [Theory]
    [InlineData(null, null, "sara@ppu.edu", "S")]
    [InlineData(" ", "", "sara@ppu.edu", "S")]
    [InlineData(null, null, null, "")]
    [InlineData(null, null, "", "")]
    public void WithoutNames_TheEmailIsUsed_AndNothingThrows(string? firstName, string? lastName, string? email, string expected)
    {
        Assert.Equal(expected, UserInitials.From(firstName, lastName, email));
    }
}
