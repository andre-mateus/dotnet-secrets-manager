using Dsm.Core;

namespace Dsm.Tests;

public class EnvFormatTests
{
    [Fact]
    public void RoundTrip_AwkwardValueAndNestedKey()
    {
        var d = new Dictionary<string, string> { ["A:B"] = "a\"b\n=é\\", ["C"] = "plain" };
        var back = EnvFormat.Import(EnvFormat.Export(d));
        Assert.Equal(d["A:B"], back["A:B"]);
        Assert.Equal("plain", back["C"]);
    }

    [Fact]
    public void Import_IgnoresCommentsAndBlanks_AcceptsUnquoted()
    {
        var back = EnvFormat.Import("# c\n\nK=v=1\n");
        Assert.Single(back);
        Assert.Equal("v=1", back["K"]);
    }
}
