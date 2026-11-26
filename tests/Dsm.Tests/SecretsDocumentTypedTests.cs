using System.Text.Json;
using System.Text.Json.Nodes;
using Dsm.Core;

namespace Dsm.Tests;

public class SecretsDocumentTypedTests
{
    static JsonNode Json(SecretsDocument d) => JsonNode.Parse(d.ToJson())!;
    static JsonNode Node(string json) => JsonNode.Parse(json)!;

    [Fact]
    public void SetNode_ObjectWithTwoArrays_RoundTripsStructure()
    {
        var d = SecretsDocument.Parse("{}");
        var obj = Node("""{"prop1":["a","b"],"prop2":["2026-01-02","2026-02-03"]}""");
        d.SetNode("Feature", obj);
        Assert.True(JsonNode.DeepEquals(Node("""{"Feature":{"prop1":["a","b"],"prop2":["2026-01-02","2026-02-03"]}}"""), Json(d)));
        Assert.Equal("b", d.Flat()["Feature:prop1:1"]);
    }

    [Fact]
    public void SetNode_ExistingKeyOrSection_Throws()
    {
        var d = SecretsDocument.Parse("""{"A":{"B":"1"}}""");
        Assert.Throws<InvalidOperationException>(() => d.SetNode("A", Node("{}")));
        Assert.Throws<InvalidOperationException>(() => d.SetNode("A:B", Node("\"x\"")));
        Assert.True(d.Exists("A"));
        Assert.True(d.Exists("A:B"));
        Assert.False(d.Exists("Z"));
    }

    [Fact]
    public void TryEdit_Number_RejectsText_FileUnchanged()
    {
        var d = SecretsDocument.Parse("""{"N":5}""");
        var before = d.ToJson();
        Assert.False(d.TryEdit("N", "abc", out var error));
        Assert.NotEmpty(error);
        Assert.Equal(before, d.ToJson());
        Assert.True(d.TryEdit("N", "7", out _));
        Assert.Equal(JsonValueKind.Number, Json(d)["N"]!.GetValueKind());
    }

    [Fact]
    public void TryEdit_Bool_Strict()
    {
        var d = SecretsDocument.Parse("""{"T":true}""");
        Assert.False(d.TryEdit("T", "maybe", out _));
        Assert.True(d.TryEdit("T", "false", out _));
        Assert.Equal(JsonValueKind.False, Json(d)["T"]!.GetValueKind());
    }

    [Fact]
    public void TryEdit_DateArrayItem_ValidatesAgainstSiblings()
    {
        var d = SecretsDocument.Parse("""{"D":["2026-01-01","2026-02-02"]}""");
        Assert.Equal(ScalarKind.Date, d.KindOf("D:0"));
        Assert.False(d.TryEdit("D:1", "nope", out _));
        Assert.True(d.TryEdit("D:1", "2026-03-04", out _));
        Assert.Equal("2026-03-04", (string?)Json(d)["D"]![1]);
    }

    [Fact]
    public void KindOf_PlainDateLookingScalar_IsText_AndMixedArrayIsText()
    {
        var d = SecretsDocument.Parse("""{"Exp":"2026-01-01","M":["2026-01-01","hello"]}""");
        Assert.Equal(ScalarKind.Text, d.KindOf("Exp"));
        Assert.Equal(ScalarKind.Text, d.KindOf("M:0"));
        Assert.True(d.TryEdit("Exp", "whatever", out _));
    }

    [Fact]
    public void TryEdit_Container_Rejected_And_UnknownKey()
    {
        var d = SecretsDocument.Parse("""{"E":[]}""");
        Assert.False(d.TryEdit("E", "x", out _));
        Assert.False(d.TryEdit("missing", "x", out _));
    }

    [Fact]
    public void EmptyContainers_AreVisibleLeaves()
    {
        var f = SecretsDocument.Parse("""{"E":[],"O":{},"K":"v"}""").Flat();
        Assert.Equal("[]", f["E"]);
        Assert.Equal("{}", f["O"]);
        Assert.Empty(SecretsDocument.Parse("{}").Flat());
    }

    [Fact]
    public void Append_ToScalarArray_UsesSiblingKind_AndOrder()
    {
        var d = SecretsDocument.Parse("""{"L":[1,2]}""");
        Assert.True(d.CanAppend("L:1"));
        Assert.Equal(ScalarKind.Number, d.ElementKind("L:0"));
        TypedValue.TryParse(ScalarKind.Number, "3", out var n, out _);
        d.AddItem("L:1", n);
        Assert.Equal("3", d.Flat()["L:2"]);
    }

    [Fact]
    public void Append_ToEmptyArray_KindUnknown_ThenWorks()
    {
        var d = SecretsDocument.Parse("""{"L":[]}""");
        Assert.True(d.CanAppend("L"));
        Assert.Null(d.ElementKind("L"));
        d.AddItem("L", Node("\"x\""));
        Assert.Equal("x", d.Flat()["L:0"]);
    }

    [Fact]
    public void Append_NotOffered_ForPlainValuesAndObjectArrays()
    {
        var d = SecretsDocument.Parse("""{"K":"v","O":[{"a":"1"}],"S":{"x":"1"}}""");
        Assert.False(d.CanAppend("K"));
        Assert.False(d.CanAppend("O:0:a"));
        Assert.False(d.CanAppend("S:x"));
        Assert.Null(d.ElementKind("O:0:a"));
    }

    [Fact]
    public void ElementKind_DateArray_And_Mixed()
    {
        var d = SecretsDocument.Parse("""{"D":["2026-01-01","2026-02-02"],"M":[1,"x"]}""");
        Assert.Equal(ScalarKind.Date, d.ElementKind("D:0"));
        Assert.Null(d.ElementKind("M:0"));
    }
}
