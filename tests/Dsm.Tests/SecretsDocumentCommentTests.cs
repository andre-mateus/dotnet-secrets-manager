using System.Text.Json;
using System.Text.Json.Nodes;
using Dsm.Core;

namespace Dsm.Tests;

public class SecretsDocumentCommentTests
{
    // Normalised to LF: git on Windows checks this file out with CRLF, and the expected strings below assume LF.
    // (CRLF behaviour has its own test, Crlf_FileKeepsItsLineEndings.)
    static readonly string F = """
        {
          // database section
          "Db": {
            "Host": "h", // the host
            /* port note */
            "Port": 5432
          },
          "Tags": [ "a", /* second */ "b" ],
          // trailing file comment
          "Last": "x"
        }
        """.ReplaceLineEndings("\n");

    static readonly string[] Comments = ["// database section", "// the host", "/* port note */", "/* second */", "// trailing file comment"];

    static JsonNode P(string s) =>
        JsonNode.Parse(s, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!;

    static bool Same(string text, string expectedJson) => JsonNode.DeepEquals(P(text), P(expectedJson));

    static void AssertComments(string text, params string[] these)
    {
        foreach (var c in these) Assert.Contains(c, text);
    }

    [Fact]
    public void RawText_IsByteExact_AndSaveWritesItUnchanged()
    {
        var d = SecretsDocument.Parse(F);
        Assert.Equal(F, d.ToJson());
        var path = Path.Combine(Path.GetTempPath(), "dsm-" + Guid.NewGuid().ToString("N"), "secrets.json");
        d.Save(path);
        Assert.Equal(F, File.ReadAllText(path));
    }

    [Fact]
    public void EditString_ChangesOnlyThatValue()
    {
        var d = SecretsDocument.Parse(F);
        Assert.True(d.TryEdit("Db:Host", "NEW", out _));
        Assert.Equal(F.Replace("\"h\"", "\"NEW\""), d.ToJson());
    }

    [Fact]
    public void EditNumber_KeepsNumberAndComments()
    {
        var d = SecretsDocument.Parse(F);
        Assert.True(d.TryEdit("Db:Port", "6000", out _));
        Assert.Equal(F.Replace("5432", "6000"), d.ToJson());
    }

    [Fact]
    public void EditArrayItem_KeepsComments()
    {
        var d = SecretsDocument.Parse(F);
        Assert.True(d.TryEdit("Tags:1", "z", out _));
        Assert.Equal(F.Replace("\"b\" ]", "\"z\" ]"), d.ToJson());
    }

    [Fact]
    public void RemoveMiddleKey_KeepsItsTrailingComment()
    {
        var d = SecretsDocument.Parse(F);
        Assert.True(d.Remove("Db:Host"));
        var t = d.ToJson();
        AssertComments(t, Comments);
        Assert.DoesNotContain("\"Host\"", t);
        Assert.True(Same(t, """{"Db":{"Port":5432},"Tags":["a","b"],"Last":"x"}"""));
    }

    [Fact]
    public void RemoveLastKey_DropsTheCommaBeforeIt_KeepsComments()
    {
        var d = SecretsDocument.Parse(F);
        Assert.True(d.Remove("Last"));
        var t = d.ToJson();
        AssertComments(t, Comments);
        Assert.True(Same(t, """{"Db":{"Host":"h","Port":5432},"Tags":["a","b"]}"""));
        Assert.DoesNotContain("],\n  // trailing", t); // no dangling comma before the trailing comment
    }

    [Fact]
    public void RemoveArrayItem_KeepsComments()
    {
        var d = SecretsDocument.Parse(F);
        Assert.True(d.Remove("Tags:0"));
        var t = d.ToJson();
        AssertComments(t, Comments);
        Assert.True(Same(t, """{"Db":{"Host":"h","Port":5432},"Tags":["b"],"Last":"x"}"""));
    }

    [Fact]
    public void AddRootKey_GoesAfterLastLine_WithMatchingIndent()
    {
        var d = SecretsDocument.Parse(F);
        d.Set("Z", "v");
        Assert.Equal(F.Replace("\"Last\": \"x\"", "\"Last\": \"x\",\n  \"Z\": \"v\""), d.ToJson());
    }

    [Fact]
    public void AddKeyInSection_NestsAfterLastMember()
    {
        var d = SecretsDocument.Parse(F);
        d.Set("Db:Extra", "e");
        Assert.Equal(F.Replace("\"Port\": 5432", "\"Port\": 5432,\n    \"Extra\": \"e\""), d.ToJson());
    }

    [Fact]
    public void AppendItem_ToInlineArray_StaysInline()
    {
        var d = SecretsDocument.Parse(F);
        TypedValue.TryParse(ScalarKind.Text, "c", out var n, out _);
        d.AddItem("Tags:1", n);
        Assert.Equal(F.Replace("\"b\" ]", "\"b\", \"c\" ]"), d.ToJson());
    }

    [Fact]
    public void SetNode_Object_KeepsAllComments_AndParsesToExpectedTree()
    {
        var d = SecretsDocument.Parse(F);
        var obj = JsonNode.Parse("""{"p1":["a","b"],"p2":["2026-01-01"]}""")!;
        d.SetNode("Feature", obj);
        var t = d.ToJson();
        AssertComments(t, Comments);
        var expected = P(F);
        expected["Feature"] = JsonNode.Parse(obj.ToJsonString());
        Assert.True(JsonNode.DeepEquals(expected, P(t)));
    }

    [Fact]
    public void RemoveSoleKey_PrunesCleanSection()
    {
        var d = SecretsDocument.Parse("""{"A":{"B":"1"},"C":"2"}""");
        Assert.True(d.Remove("A:B"));
        Assert.Equal("""{"C":"2"}""", d.ToJson());
    }

    [Fact]
    public void RemoveSoleKey_SectionWithComment_IsNotPruned_CommentSurvives()
    {
        var d = SecretsDocument.Parse("""{"A":{ /*keep*/ "B":"1"},"C":"2"}""");
        Assert.True(d.Remove("A:B"));
        var t = d.ToJson();
        Assert.Contains("/*keep*/", t);
        Assert.True(Same(t, """{"A":{},"C":"2"}"""));
        Assert.Equal("{}", d.Flat()["A"]);
    }

    [Fact]
    public void Crlf_FileKeepsItsLineEndings()
    {
        var d = SecretsDocument.Parse("{\r\n  \"A\": \"1\"\r\n}");
        d.Set("Z", "v");
        var t = d.ToJson();
        Assert.Equal("{\r\n  \"A\": \"1\",\r\n  \"Z\": \"v\"\r\n}", t);
        Assert.DoesNotContain("\n", t.Replace("\r\n", ""));
    }

    [Fact]
    public void EmptyObjectWithOnlyAComment_GetsKeyAndKeepsComment()
    {
        var d = SecretsDocument.Parse("{ // only a comment\n}");
        d.Set("K", "v");
        Assert.Equal("{ // only a comment\n  \"K\": \"v\"\n}", d.ToJson());
    }

    [Fact]
    public void EmptyObject_GetsKeyOnItsOwnLine()
    {
        var d = SecretsDocument.Parse("{}");
        d.Set("K", "v");
        Assert.Equal("{\n  \"K\": \"v\"\n}", d.ToJson());
    }

    [Fact]
    public void TrailingCommaFile_KeepsStyle()
    {
        var d = SecretsDocument.Parse("{\n  \"A\": \"1\",\n}");
        d.Set("Z", "v");
        Assert.Equal("{\n  \"A\": \"1\",\n  \"Z\": \"v\",\n}", d.ToJson());
    }

    [Fact]
    public void TrailingSameLineComment_StaysWithItsOwnEntry_WhenAdding()
    {
        var d = SecretsDocument.Parse("{\n  \"A\": \"1\" // note about A\n}");
        d.Set("Z", "v");
        Assert.Equal("{\n  \"A\": \"1\", // note about A\n  \"Z\": \"v\"\n}", d.ToJson());
    }

    [Fact]
    public void ManyEdits_InARow_NeverLoseAComment_AndStayValid()
    {
        var d = SecretsDocument.Parse(F);
        d.Set("Db:Extra", "e");
        d.TryEdit("Db:Port", "1", out _);
        d.Remove("Db:Host");
        d.Set("New", "n");
        d.Remove("Last");
        TypedValue.TryParse(ScalarKind.Text, "q", out var n, out _);
        d.AddItem("Tags:0", n);
        AssertComments(d.ToJson(), Comments);
        Assert.Equal("q", d.Flat()["Tags:2"]);
    }
}
