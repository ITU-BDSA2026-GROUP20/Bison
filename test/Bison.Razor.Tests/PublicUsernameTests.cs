using Bison.Core.utils;

namespace Bison.Razor.Tests;

public class PublicUsernameTests
{
    [Theory]
    [InlineData("BirdWatcher")]
    [InlineData("Bird_123")]
    [InlineData("Bird-Watcher")]
    [InlineData("abc")]
    [InlineData("123456789012345678901234567890")]
    public void ValidUsernameIsAccepted(string name)
    {
        Assert.True(PublicUsername.IsValid(name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("1234567890123456789012345678901")]
    [InlineData("Bird Watcher")]
    [InlineData("bird@mail.dk")]
    [InlineData("Guest_123")]
    [InlineData("guest_123")]
    [InlineData("GUEST_123")]
    [InlineData("<script>")]
    [InlineData("Bird\n")]
    public void InvalidUsernameIsRejected(string? name)
    {
        Assert.False(PublicUsername.IsValid(name));
    }
}