using Game.Controls;
using Xunit;

public sealed class InputBindingMigrationTests
{
    const string OldAction = "DrivingKeyboard/Accelerate";
    const string NewAction = "DrivingKeyboard/Throttle";
    const string BindingId = "c097bdb0-04be-45e8-9159-4cba6353db48";

    static readonly string[,] Renames = { { OldAction, NewAction } };

    [Theory]
    [InlineData("")]
    [InlineData(" ", "    ")]
    [InlineData("\t")]
    [InlineData("\r\n    ", "\n  ", " ")]
    public void RenamesSameActionInEachLayout(string afterColon, string indent = "", string beforeColon = "")
    {
        string prefix = "{\"bindings\":[" + indent + "{\"action\"" + beforeColon + ":" + afterColon + "\"";
        string suffix = "\",\"id\":\"" + BindingId + "\",\"path\":\"<Keyboard>/i\"," +
            "\"interactions\":\"DrivingKeyboard/Accelerate\",\"processors\":\"\"," +
            "\"note\":\"\\\"action\\\":\\\"DrivingKeyboard/Accelerate\\\"\"}," +
            "{\"action\":\"DrivingKeyboard/AccelerateMore\"}]}";

        Assert.Equal(prefix + NewAction + suffix,
            InputBindingsStore.RenameActions(prefix + OldAction + suffix, Renames));
    }

    [Fact]
    public void OnlyChangesActionFieldsOnBindingEntries()
    {
        string prefix = "{\"action\":\"" + OldAction + "\",\"metadata\":{\"bindings\":[{\"action\":\"" +
            OldAction + "\"}]},\"bindings\":[{\"details\":{\"action\":\"" + OldAction + "\"},\"action\":\"";
        const string suffix = "\"},{\"action\":42},{\"action\":null}]}";

        Assert.Equal(prefix + NewAction + suffix,
            InputBindingsStore.RenameActions(prefix + OldAction + suffix, Renames));
    }

    [Fact]
    public void DecodesEscapedNamesAndQuotesReplacement()
    {
        const string prefix = "{\"bindings\":[{\"act\\u0069on\":\"";
        const string suffix = "\"}]}";
        string[,] renames = { { OldAction, "DrivingKeyboard/Zażółć \"gaz\"" } };

        Assert.Equal(prefix + "DrivingKeyboard/Zażółć \\\"gaz\\\"" + suffix,
            InputBindingsStore.RenameActions(prefix + "DrivingKeyboard\\/Acceler\\u0061te" + suffix, renames));
    }

    [Fact]
    public void LeavesMalformedDocumentForLoadValidation()
    {
        const string malformed = "{\"bindings\":[{\"action\":\"DrivingKeyboard/Accelerate\"}],";

        Assert.Equal(malformed, InputBindingsStore.RenameActions(malformed, Renames));
    }
}
