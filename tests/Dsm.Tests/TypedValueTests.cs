using System.Text.Json;
using Dsm.Core;

namespace Dsm.Tests;

public class TypedValueTests
{
    [Theory]
    [InlineData(ScalarKind.Number, "-3")]
    [InlineData(ScalarKind.Number, "1.5")]
    [InlineData(ScalarKind.Number, "1e3")]
    [InlineData(ScalarKind.Number, " 42 ")]
    [InlineData(ScalarKind.Bool, "true")]
    [InlineData(ScalarKind.Bool, "False")]
    [InlineData(ScalarKind.Date, "2026-11-26")]
    [InlineData(ScalarKind.DateTime, "2026-11-26T10:30:00Z")]
    [InlineData(ScalarKind.DateTime, "2026-11-26T10:30:00.123+01:00")]
    [InlineData(ScalarKind.DateTime, "2026-11-26T10:30")]
    [InlineData(ScalarKind.Text, "")]
    [InlineData(ScalarKind.Text, "anything \"at\" all")]
    public void Accepts(ScalarKind kind, string text)
    {
        Assert.True(TypedValue.TryParse(kind, text, out var node, out var error), error);
        Assert.NotNull(node);
    }

    [Theory]
    [InlineData(ScalarKind.Number, "abc")]
    [InlineData(ScalarKind.Number, "NaN")]
    [InlineData(ScalarKind.Number, "")]
    [InlineData(ScalarKind.Number, "1,5")]
    [InlineData(ScalarKind.Bool, "yes")]
    [InlineData(ScalarKind.Bool, "")]
    [InlineData(ScalarKind.Date, "2026-13-01")]
    [InlineData(ScalarKind.Date, "26/11/2026")]
    [InlineData(ScalarKind.Date, "2026-11-26T10:30:00Z")]
    [InlineData(ScalarKind.DateTime, "2026-11-26")]
    [InlineData(ScalarKind.DateTime, "2026-11-26 10:30")]
    [InlineData(ScalarKind.DateTime, "2026-11-31T10:30:00Z")]
    public void Rejects_WithMessage(ScalarKind kind, string text)
    {
        Assert.False(TypedValue.TryParse(kind, text, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void Parsed_JsonKinds_AreRight()
    {
        TypedValue.TryParse(ScalarKind.Number, "1.50", out var n, out _);
        TypedValue.TryParse(ScalarKind.Bool, "TRUE", out var b, out _);
        TypedValue.TryParse(ScalarKind.Date, "2026-11-26", out var d, out _);
        Assert.Equal(JsonValueKind.Number, n.GetValueKind());
        Assert.Equal("1.50", n.ToJsonString());
        Assert.Equal(JsonValueKind.True, b.GetValueKind());
        Assert.Equal("2026-11-26", (string?)d);
    }
}
