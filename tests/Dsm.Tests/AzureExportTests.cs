using System.Text.Json.Nodes;
using Dsm.Core;

namespace Dsm.Tests;

public class AzureExportTests
{
    static AzureExportResult Run(string json, AzureTarget target, bool sticky = false) =>
        AzureExport.Build(SecretsDocument.Parse(json), target, sticky);

    static JsonArray Items(AzureExportResult r) => JsonNode.Parse(r.Json)!.AsArray();

    static string[] Names(AzureExportResult r) => Items(r).Select(i => (string)i!["name"]!).ToArray();

    const string Typical = """{"Db":{"Host":"h","Port":5432},"Flag":true,"L":["a","b"]}""";

    [Fact]
    public void Linux_UsesDoubleUnderscore_ValuesAreStrings_NotSticky()
    {
        var r = Run(Typical, AzureTarget.Linux);
        Assert.Equal(["Db__Host", "Db__Port", "Flag", "L__0", "L__1"], Names(r));
        Assert.Equal(["h", "5432", "true", "a", "b"], Items(r).Select(i => (string)i!["value"]!).ToArray());
        Assert.All(Items(r), i => Assert.False((bool)i!["slotSetting"]!));
        Assert.Empty(r.Skipped);
        Assert.Empty(r.Warnings);
        Assert.Equal(5, r.Count);
    }

    [Fact]
    public void Windows_KeepsColons()
    {
        Assert.Equal(["Db:Host", "Db:Port", "Flag", "L:0", "L:1"], Names(Run(Typical, AzureTarget.Windows)));
    }

    [Fact]
    public void Sticky_SetsSlotSetting()
    {
        Assert.All(Items(Run(Typical, AzureTarget.Linux, sticky: true)), i => Assert.True((bool)i!["slotSetting"]!));
    }

    [Fact]
    public void Linux_DotBecomesUnderscore_WithWarning()
    {
        var r = Run("""{"A.B":"1"}""", AzureTarget.Linux);
        Assert.Equal(["A_B"], Names(r));
        Assert.Single(r.Warnings);
    }

    [Fact]
    public void Linux_InvalidNames_AreSkippedAndListed()
    {
        var r = Run("""{"A-B":"1","1abc":"2","A B":"3","ok":"4"}""", AzureTarget.Linux);
        Assert.Equal(["ok"], Names(r));
        Assert.Equal(3, r.Skipped.Count);
    }

    [Fact]
    public void Linux_NameLimit_Is64_AfterConversion()
    {
        var ok = new string('x', 64);
        var tooLong = new string('x', 65);
        var viaSeparator = new string('x', 62) + ":y"; // becomes 62 + 2 + 1 = 65
        var r = Run($$"""{"{{ok}}":"1","{{tooLong}}":"2","{{viaSeparator}}":"3"}""", AzureTarget.Linux);
        Assert.Equal([ok], Names(r));
        Assert.Equal(2, r.Skipped.Count);
        Assert.All(r.Skipped, s => Assert.Contains("64", s));
    }

    [Fact]
    public void Windows_NameLimit_NotApplied()
    {
        var r = Run($$"""{"{{new string('x', 100)}}":"1"}""", AzureTarget.Windows);
        Assert.Single(Names(r));
        Assert.Empty(r.Skipped);
    }

    [Fact]
    public void Windows_HyphenWarns_SpaceSkips()
    {
        var r = Run("""{"A-B":"1","A B":"2"}""", AzureTarget.Windows);
        Assert.Equal(["A-B"], Names(r));
        Assert.Single(r.Warnings);
        Assert.Single(r.Skipped);
    }

    [Fact]
    public void Collisions_AfterConversionOrIgnoringCase_KeepFirstOnly()
    {
        var r = Run("""{"A:B":"1","A__B":"2","Foo":"3","foo":"4"}""", AzureTarget.Linux);
        Assert.Equal(["A__B", "Foo"], Names(r));
        Assert.Equal(2, r.Skipped.Count);
    }

    [Fact]
    public void EmptyContainers_Skipped()
    {
        var r = Run("""{"E":[],"O":{},"K":"v"}""", AzureTarget.Linux);
        Assert.Equal(["K"], Names(r));
        Assert.Equal(2, r.Skipped.Count);
    }

    [Fact]
    public void ReservedPrefixes_Warn_ButAreStillExported()
    {
        var r = Run("""{"WEBSITE_X":"1","website_y":"2","SQLCONNSTR_Db":"3","Plain":"4"}""", AzureTarget.Linux);
        Assert.Equal(4, r.Count);
        Assert.Equal(3, r.Warnings.Count);
    }

    [Fact]
    public void AwkwardValuesAndNull_RoundTripThroughJson()
    {
        var value = "a\"b\n=é\\<&>";
        var doc = SecretsDocument.Parse("{}");
        doc.Set("K", value);
        doc.Set("N", "x");
        var r = AzureExport.Build(doc, AzureTarget.Linux, false);
        Assert.Equal(value, (string)Items(r).First(i => (string)i!["name"]! == "K")!["value"]!);

        var withNull = Run("""{"N":null}""", AzureTarget.Linux);
        Assert.Equal("", (string)Items(withNull)[0]!["value"]!);
    }

    [Fact]
    public void EmptyDocument_IsEmptyArray()
    {
        var r = Run("{}", AzureTarget.Linux);
        Assert.Equal("[]", r.Json);
        Assert.Equal(0, r.Count);
    }
}
