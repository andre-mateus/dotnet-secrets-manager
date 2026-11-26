using System.Text.Json;
using System.Text.Json.Nodes;
using Dsm.Core;

namespace Dsm.Tests;

public class SecretsDocumentTests
{
    static string Tmp() => Path.Combine(Path.GetTempPath(), "dsm-" + Guid.NewGuid().ToString("N"));

    static JsonNode Json(SecretsDocument d) => JsonNode.Parse(d.ToJson())!;

    [Fact]
    public void Edit_NestedFile_StaysNested_AndKeepsTypes()
    {
        var d = SecretsDocument.Parse("""{"A":{"B":"1","C":2},"D":true}""");
        d.Set("A:B", "x");
        var j = Json(d);
        Assert.Equal("x", (string?)j["A"]!["B"]);
        Assert.Equal(JsonValueKind.Number, j["A"]!["C"]!.GetValueKind());
        Assert.Equal(JsonValueKind.True, j["D"]!.GetValueKind());
        Assert.Null(j["A:B"]);
    }

    [Fact]
    public void Edit_Number_KeepsNumber_WhenStillANumber_ElseString()
    {
        var d = SecretsDocument.Parse("""{"A":{"C":2}}""");
        d.Set("A:C", "5");
        Assert.Equal(JsonValueKind.Number, Json(d)["A"]!["C"]!.GetValueKind());
        d.Set("A:C", "abc");
        Assert.Equal("abc", (string?)Json(d)["A"]!["C"]);
    }

    [Fact]
    public void Edit_FlatLiteralKey_StaysLiteral()
    {
        var d = SecretsDocument.Parse("""{"A:B":"1"}""");
        d.Set("A:B", "2");
        Assert.Equal("2", (string?)Json(d)["A:B"]);
        Assert.Single(d.Flat());
    }

    [Fact]
    public void Add_IntoExistingSection_Nests()
    {
        var d = SecretsDocument.Parse("""{"A":{"B":"1"}}""");
        d.Set("A:E", "v");
        Assert.Equal("v", (string?)Json(d)["A"]!["E"]);
    }

    [Fact]
    public void Add_NewSection_InNestedFile_Nests()
    {
        var d = SecretsDocument.Parse("""{"A":{"B":"1"}}""");
        d.Set("N:M", "v");
        Assert.Equal("v", (string?)Json(d)["N"]!["M"]);
    }

    [Fact]
    public void Add_InFlatFile_StaysFlat()
    {
        var d = SecretsDocument.Parse("""{"K":"1"}""");
        d.Set("X:Y", "v");
        Assert.Equal("v", (string?)Json(d)["X:Y"]);
    }

    [Fact]
    public void Add_UnderPlainValue_FallsBackToFlatKey()
    {
        var d = SecretsDocument.Parse("""{"A":"plain","S":{"T":"1"}}""");
        d.Set("A:B", "v");
        Assert.Equal("plain", (string?)Json(d)["A"]);
        Assert.Equal("v", (string?)Json(d)["A:B"]);
    }

    [Fact]
    public void Remove_PrunesEmptySection_KeepsSiblings()
    {
        var d = SecretsDocument.Parse("""{"A":{"B":"1"},"C":"2"}""");
        Assert.True(d.Remove("A:B"));
        var j = Json(d);
        Assert.Null(j["A"]);
        Assert.Equal("2", (string?)j["C"]);
        Assert.False(d.Remove("nope"));
    }

    [Fact]
    public void Arrays_FlatIndexed_EditKeepsArray()
    {
        var d = SecretsDocument.Parse("""{"L":["x","y"]}""");
        Assert.Equal("y", d.Flat()["L:1"]);
        d.Set("L:1", "z");
        Assert.Equal("z", (string?)Json(d)["L"]![1]);
    }

    [Fact]
    public void Flat_ShowsNestedAndLiteralAndTypes()
    {
        var f = SecretsDocument.Parse("""{"A":{"B":"1"},"C:D":"2","N":3,"T":true,"Z":null}""").Flat();
        Assert.Equal("1", f["A:B"]);
        Assert.Equal("2", f["C:D"]);
        Assert.Equal("3", f["N"]);
        Assert.Equal("true", f["T"]);
        Assert.Equal("", f["Z"]);
    }

    [Fact]
    public void Save_Load_RoundTrip_AwkwardValue_NoTempLeft()
    {
        var path = Path.Combine(Tmp(), "secrets.json");
        var d = SecretsDocument.Parse("{}");
        var value = "a\"b\n=é\\<&>";
        d.Set("K", value);
        d.Save(path);
        Assert.Equal(value, SecretsDocument.Load(path).Flat()["K"]);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Load_MissingFile_Empty() =>
        Assert.Empty(SecretsDocument.Load(Path.Combine(Tmp(), "nope.json")).Flat());

    [Fact]
    public void Load_Malformed_ThrowsAndLeavesFile()
    {
        var path = Path.Combine(Tmp(), "secrets.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{ not json");
        Assert.Throws<InvalidDataException>(() => SecretsDocument.Load(path));
        Assert.Equal("{ not json", File.ReadAllText(path));
    }

    [Theory]
    [InlineData("[1]")]
    [InlineData("{")]
    [InlineData("\"str\"")]
    public void Parse_Invalid_Throws(string json) =>
        Assert.Throws<InvalidDataException>(() => SecretsDocument.Parse(json));

    [Fact]
    public void RawEdit_PreservesExactStructure()
    {
        var raw = """{"A":{"B":{"C":"1"}},"L":[1,2],"E":{}}""";
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(raw), Json(SecretsDocument.Parse(raw))));
    }
}
