namespace SpotFix.Mobile;

/// <summary>
/// The API on the development computer. The iOS simulator shares its network; an Android phone reaches it
/// through the USB cable (adb reverse). A hosted HTTPS address replaces this for release.
/// </summary>
internal static class ApiAddress
{
    public static Uri Current { get; } = new("http://localhost:5080/");
}
