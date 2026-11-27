using Dsm.Core;

namespace Dsm.Tests;

public class JsonLexerTests
{
    // One letter per character, so a line reads as a picture:
    //   . plain   K property name   S string   N number   W true/false/null   C comment   P punctuation
    static string Picture(JsonToken[] kinds) => string.Concat(kinds.Select(k => k switch
    {
        JsonToken.Plain => '.', JsonToken.Key => 'K', JsonToken.String => 'S', JsonToken.Number => 'N',
        JsonToken.Keyword => 'W', JsonToken.Comment => 'C', _ => 'P',
    }));

    static string Picture(string line)
    {
        var inBlockComment = false;
        return Picture(JsonLexer.ClassifyLine(line, ref inBlockComment));
    }

    [Theory]
    [InlineData("{", "P")]
    [InlineData("  \"Jwt\": {", "..KKKKKP.P")]
    [InlineData("\"a\": \"b\",", "KKKP.SSSP")]
    [InlineData("\"n\": 12,", "KKKP.NNP")]
    [InlineData("\"n\": -1.5e+3 }", "KKKP.NNNNNNN.P")]
    [InlineData("\"on\": true, \"x\": null", "KKKKP.WWWWP.KKKP.WWWW")]
    [InlineData("[1, 2]", "PNP.NP")]
    [InlineData("\"a\"  : 1", "KKK..P.N")] // spaces before the colon still make it a property name
    [InlineData("\"a\"", "SSS")]            // no colon after it: a value
    public void Lines_AreClassifiedCharacterByCharacter(string line, string expected) => Assert.Equal(expected, Picture(line));

    [Theory]
    [InlineData("  // note", "..CCCCCCC")]
    [InlineData("\"a\": 1, // hi", "KKKP.NP.CCCCC")]
    [InlineData("\"https://x.test/a\"", "SSSSSSSSSSSSSSSSSS")] // slashes inside a string are not a comment
    [InlineData("/* hi */ 12", "CCCCCCCC.NN")]
    public void Comments_AreRecognised_OnlyOutsideStrings(string line, string expected) => Assert.Equal(expected, Picture(line));

    [Fact]
    public void BlockComment_CanSpanSeveralLines()
    {
        var kinds = JsonLexer.Classify("1 /* one\ntwo\nthree */ 2");
        Assert.Equal("N.CCCCCC", Picture(kinds[0]));
        Assert.Equal("CCC", Picture(kinds[1]));
        Assert.Equal("CCCCCCCC.N", Picture(kinds[2]));
    }

    [Fact]
    public void EscapedQuote_DoesNotEndTheString() => Assert.Equal("SSSSSS", Picture("\"a\\\"b\""));

    [Fact]
    public void BrokenAndHalfTypedText_StillGetsColoured_WithoutThrowing()
    {
        Assert.Equal("KKKKKKKKKKP.SSSS", Picture("\"unclosed\": \"abc")); // the string is cut off at the end of the line
        Assert.Equal("SSSS", Picture("\"abc"));
        Assert.Equal("..", Picture("@#"));
        Assert.Equal("", Picture(""));
    }

    [Theory]
    [InlineData("nullok", "......")]
    [InlineData("falsey", "......")]
    [InlineData("true ", "WWWW.")]
    [InlineData("ab12", "....")]   // digits inside a word are not a number
    [InlineData("\"12\"", "SSSS")]  // nor inside a string
    [InlineData("-", ".")]         // a lone minus is not a number
    [InlineData("-5", "NN")]
    public void WordsAndNumbers_MustStandAlone(string line, string expected) => Assert.Equal(expected, Picture(line));

    [Fact]
    public void ThereIsOneTokenPerCharacter()
    {
        const string line = "  \"Server=localhost,1433;Database=Orders\": 1 // x";
        var inBlockComment = false;
        Assert.Equal(line.Length, JsonLexer.ClassifyLine(line, ref inBlockComment).Length);
    }
}
