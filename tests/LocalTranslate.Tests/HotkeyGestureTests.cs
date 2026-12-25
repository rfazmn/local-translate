using LocalTranslate.Core.Settings;
using Xunit;

namespace LocalTranslate.Tests;

public class HotkeyGestureTests
{
    [Theory]
    [InlineData("Win+Alt+Q", "Win+Alt+Q")]
    [InlineData("shift + ctrl + f9", "Ctrl+Shift+F9")]
    [InlineData("F8", "F8")]
    [InlineData("printscreen", "PrintScreen")]
    [InlineData("win+shift+oem4", "Win+Shift+Oem4")]
    [InlineData("Ctrl+Space", "Ctrl+Space")]
    [InlineData("Ctrl+Shift+C", "Ctrl+Shift+C")]
    public void TryParse_ValidText_NormalizesIt(string text, string expected)
    {
        Assert.True(HotkeyGesture.TryParse(text, out var gesture));
        Assert.Equal(expected, gesture.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("Q")]
    [InlineData("Shift+A")]
    [InlineData("Ctrl+")]
    [InlineData("Foo+A")]
    [InlineData("Ctrl+F25")]
    [InlineData("Ctrl+ğ")]
    [InlineData("Space")]
    [InlineData("Shift+Enter")]
    [InlineData("Ctrl+C")]
    [InlineData("Ctrl+V")]
    public void TryParse_InvalidOrTypingKey_ReturnsFalse(string? text) => Assert.False(HotkeyGesture.TryParse(text, out _));

    [Theory]
    [InlineData("Ctrl+Alt+T", true)]
    [InlineData("Win+Alt+Q", false)]
    [InlineData("Win+Ctrl+Alt+Q", false)]
    public void ConflictsWithAltGr_CtrlAltWithoutWin_IsTrue(string text, bool expected)
    {
        Assert.True(HotkeyGesture.TryParse(text, out var gesture));
        Assert.Equal(expected, gesture.ConflictsWithAltGr);
    }

    [Theory]
    [InlineData("Win+Alt+Q", "Win+Ctrl+Alt+Q")]
    [InlineData("Win+Alt+Shift+F8", "Win+Ctrl+Alt+Shift+F8")]
    [InlineData("Alt+Q", null)]
    [InlineData("Win+Ctrl+Alt+Q", null)]
    [InlineData("Win+Q", null)]
    public void AltGrVariant_WinAlt_AddsControl(string text, string? expected)
    {
        Assert.True(HotkeyGesture.TryParse(text, out var gesture));
        Assert.Equal(expected, gesture.AltGrVariant?.ToString());
    }

    [Fact]
    public void TryParse_EveryKey_KeepsItsName() => Assert.All(HotkeyKeys.All, key =>
    {
        Assert.True(HotkeyGesture.TryParse($"Win+{key}", out var gesture));
        Assert.Equal($"Win+{key}", gesture.ToString());
    });

    [Fact]
    public void Defaults_AllShortcuts_AreDifferentAndUsable()
    {
        HotkeyGesture[] defaults = [HotkeyGesture.Default, HotkeyGesture.DefaultReplace, HotkeyGesture.DefaultArea, HotkeyGesture.DefaultReadAloud, HotkeyGesture.DefaultOpen];
        Assert.Equal(defaults.Length, defaults.Distinct().Count());
        Assert.All(defaults, gesture => Assert.Null(gesture.Problem));
    }
}
