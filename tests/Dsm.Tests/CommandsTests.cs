using System.Text.Json;
using System.Text.Json.Nodes;
using Dsm.Cli;
using Dsm.Core;

namespace Dsm.Tests;

public sealed class CommandsTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "dsm-cmd-" + Guid.NewGuid().ToString("N"));

    public CommandsTests() => Directory.CreateDirectory(_root);

    public void Dispose()
    {
        try { Directory.Delete(_root, true); } catch (IOException) { }
    }

    string Secrets => Path.Combine(_root, "secrets");

    string Dir(string name)
    {
        var d = Path.Combine(_root, name);
        Directory.CreateDirectory(d);
        return d;
    }

    // A folder with one project. id = null means no UserSecretsId yet; json seeds its secrets file.
    string Project(string name = "App", string? id = "app-id", string? json = null)
    {
        var dir = Dir(name);
        var group = id is null ? "" : $"<UserSecretsId>{id}</UserSecretsId>";
        File.WriteAllText(Path.Combine(dir, name + ".csproj"), $"<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>{group}</PropertyGroup></Project>");
        if (id is not null && json is not null)
        {
            var file = SecretsDocument.PathFor(id, Secrets);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, json);
        }
        return dir;
    }

    (int Code, string Out, string Err) Run(string cwd, string stdin, bool interactive, params string[] args)
    {
        var o = new StringWriter();
        var e = new StringWriter();
        var ctx = new CommandContext
        {
            In = new StringReader(stdin), Out = o, Err = e, Interactive = interactive, Cwd = cwd, SecretsRoot = Secrets,
        };
        var code = CliHost.Run(CliHost.CreateRoot("dsm", ctx), args, ctx);
        return (code, o.ToString(), e.ToString());
    }

    (int Code, string Out, string Err) Run(string cwd, params string[] args) => Run(cwd, "", false, args);

    string SecretsFile(string id = "app-id") => SecretsDocument.PathFor(id, Secrets);

    string ReadSecrets(string id = "app-id") => File.ReadAllText(SecretsFile(id));

    static string[] Lines(string text) => text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    static JsonNode Json(string text) =>
        JsonNode.Parse(text, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!;

    // ---- basics --------------------------------------------------------------------------------------

    [Fact]
    public void Help_ListsTheCommands_AndExitsOk()
    {
        var r = Run(Project(), "--help");
        Assert.Equal(0, r.Code);
        foreach (var word in new[] { "list", "get", "set", "remove", "init", "path" }) Assert.Contains(word, r.Out);
    }

    [Fact]
    public void CommandHelp_WorksWithoutTheRequiredArguments()
    {
        var r = Run(Project(), "set", "--help");
        Assert.Equal(0, r.Code);
        Assert.Contains("--type", r.Out);
    }

    [Fact]
    public void UnknownCommand_IsUsageError() => Assert.Equal(2, Run(Project(), "nope").Code);

    [Fact]
    public void UnknownOption_IsUsageError()
    {
        var r = Run(Project(), "list", "--bogus");
        Assert.Equal(2, r.Code);
        Assert.Contains("--bogus", r.Err);
    }

    [Fact]
    public void OptionWithoutItsValue_IsUsageError() => Assert.Equal(2, Run(Project(), "list", "-p").Code);

    // ---- list ----------------------------------------------------------------------------------------

    [Fact]
    public void List_ShowsKeysOnly_ByDefault()
    {
        var r = Run(Project(json: """{"B":"secret-b","A":{"X":"secret-x"}}"""), "list");
        Assert.Equal(0, r.Code);
        Assert.Equal(["A:X", "B"], Lines(r.Out));
        Assert.DoesNotContain("secret", r.Out);
    }

    [Fact]
    public void List_Values_PrintsKeyEqualsValue()
    {
        var r = Run(Project(json: """{"B":"2","A":{"X":"1"}}"""), "list", "--values");
        Assert.Equal(["A:X = 1", "B = 2"], Lines(r.Out));
    }

    [Fact]
    public void List_Json_IsAnArrayOfKeys_OrAnObjectWithValues()
    {
        var d = Project(json: """{"B":"2","A":{"X":"1"}}""");
        var keys = Json(Run(d, "list", "--json").Out);
        Assert.True(JsonNode.DeepEquals(Json("""["A:X","B"]"""), keys));
        var values = Json(Run(d, "list", "--json", "--values").Out);
        Assert.True(JsonNode.DeepEquals(Json("""{"A:X":"1","B":"2"}"""), values));
    }

    [Fact]
    public void List_WithNoSecrets_IsEmptyAndOk()
    {
        var r = Run(Project(json: "{}"), "list");
        Assert.Equal(0, r.Code);
        Assert.Empty(r.Out);
    }

    [Fact]
    public void List_ProjectWithoutId_FailsAndPointsToInit()
    {
        var r = Run(Project(id: null), "list");
        Assert.Equal(1, r.Code);
        Assert.Contains("dsm init", r.Err);
    }

    // ---- get -----------------------------------------------------------------------------------------

    [Fact]
    public void Get_PrintsTheValue_AlsoForNestedKeys()
    {
        var d = Project(json: """{"Db":{"Host":"h"},"K":"v"}""");
        Assert.Equal("h", Lines(Run(d, "get", "Db:Host").Out).Single());
        Assert.Equal("v", Lines(Run(d, "get", "K").Out).Single());
    }

    [Fact]
    public void Get_Missing_IsExit1_WithNothingOnStdout()
    {
        var r = Run(Project(json: """{"K":"v"}"""), "get", "Nope");
        Assert.Equal(1, r.Code);
        Assert.Empty(r.Out);
        Assert.Contains("not found", r.Err);
    }

    [Fact]
    public void Get_WithoutAKey_IsUsageError() => Assert.Equal(2, Run(Project(), "get").Code);

    // ---- set -----------------------------------------------------------------------------------------

    [Fact]
    public void Set_NewKey_IsStored_AndGetReadsItBack()
    {
        var d = Project(json: "{}");
        Assert.Equal(0, Run(d, "set", "Api:Key", "abc").Code);
        Assert.Equal("abc", Lines(Run(d, "get", "Api:Key").Out).Single());
    }

    [Fact]
    public void Set_ExistingNumber_RejectsText_AndLeavesTheFileAlone()
    {
        var d = Project(json: """{"N":5}""");
        var before = ReadSecrets();
        var r = Run(d, "set", "N", "abc");
        Assert.Equal(1, r.Code);
        Assert.Contains("number", r.Err);
        Assert.Equal(before, ReadSecrets());
    }

    [Fact]
    public void Set_ExistingNumber_AcceptsANumber_AndKeepsItANumber()
    {
        var d = Project(json: """{"N":5}""");
        Assert.Equal(0, Run(d, "set", "N", "7").Code);
        Assert.Equal(JsonValueKind.Number, Json(ReadSecrets())["N"]!.GetValueKind());
    }

    [Fact]
    public void Set_DateArrayItem_IsCheckedAgainstItsSiblings()
    {
        var d = Project(json: """{"D":["2026-01-01","2026-02-02"]}""");
        Assert.Equal(1, Run(d, "set", "D:1", "nope").Code);
        Assert.Equal(0, Run(d, "set", "D:1", "2026-03-04").Code);
        Assert.Equal("2026-03-04", (string?)Json(ReadSecrets())["D"]![1]);
    }

    [Fact]
    public void Set_NewKey_WithType_IsValidated()
    {
        var d = Project(json: "{}");
        Assert.Equal(1, Run(d, "set", "N", "abc", "--type", "number").Code);
        Assert.Equal(0, Run(d, "set", "N", "5", "--type", "number").Code);
        Assert.Equal(JsonValueKind.Number, Json(ReadSecrets())["N"]!.GetValueKind());
        Assert.Equal(0, Run(d, "set", "B", "true", "-t", "bool").Code);
        Assert.Equal(JsonValueKind.True, Json(ReadSecrets())["B"]!.GetValueKind());
    }

    [Fact]
    public void Set_UnknownType_IsUsageError() => Assert.Equal(2, Run(Project(json: "{}"), "set", "K", "v", "--type", "colour").Code);

    [Fact]
    public void Set_TypeOnAnExistingKey_IsRefused()
    {
        var r = Run(Project(json: """{"K":"v"}"""), "set", "K", "w", "--type", "number");
        Assert.Equal(1, r.Code);
        Assert.Contains("new keys", r.Err);
    }

    [Fact]
    public void Set_Json_CreatesAnObjectWithArrays()
    {
        var d = Project(json: "{}");
        var r = Run(d, "set", "Feature", "--json", """{"p1":["a","b"],"p2":["2026-01-01"]}""");
        Assert.Equal(0, r.Code);
        Assert.True(JsonNode.DeepEquals(Json("""{"Feature":{"p1":["a","b"],"p2":["2026-01-01"]}}"""), Json(ReadSecrets())));
    }

    [Fact]
    public void Set_Json_Problems_AreRefused()
    {
        var d = Project(json: """{"K":"v"}""");
        Assert.Equal(1, Run(d, "set", "New", "--json", "{ nope").Code);
        Assert.Equal(1, Run(d, "set", "New", "--json", "null").Code);
        Assert.Equal(1, Run(d, "set", "K", "--json", "{}").Code); // exists
        Assert.Equal(2, Run(d, "set", "New", "x", "--json", "{}").Code); // both a value and --json
        Assert.Equal(2, Run(d, "set", "New", "--json", "{}", "--type", "text").Code);
    }

    [Theory]
    [InlineData("secret\n")]
    [InlineData("secret\r\n")]
    [InlineData("secret")]
    public void Set_DashReadsTheValueFromStdin_WithoutTheTrailingNewline(string stdin)
    {
        var d = Project(json: "{}");
        Assert.Equal(0, Run(d, stdin, false, "set", "K", "-").Code);
        Assert.Equal("secret", Lines(Run(d, "get", "K").Out).Single());
    }

    [Fact]
    public void Set_DoubleDash_AllowsAValueThatStartsWithADash()
    {
        var d = Project(json: "{}");
        Assert.Equal(0, Run(d, "set", "K", "--", "-dash").Code);
        Assert.Equal("-dash", Lines(Run(d, "get", "K").Out).Single());
    }

    [Theory]
    [InlineData("--yess")]
    [InlineData("-dash")]
    [InlineData("-p")]
    public void Set_ValueThatLooksLikeAnOption_IsRefused_NotStored(string typo)
    {
        var d = Project(json: "{}");
        var r = Run(d, "set", "K", typo);
        Assert.Equal(2, r.Code);
        Assert.NotEmpty(r.Err);
        Assert.Equal("{}", ReadSecrets()); // nothing was stored
    }

    [Theory]
    [InlineData("-5")]
    [InlineData("-1.5e3")]
    [InlineData("-")]
    public void Set_NegativeNumbers_AreValues(string number)
    {
        var d = Project(json: "{}");
        Assert.Equal(0, Run(d, "x", false, "set", "K", number).Code);
    }

    [Fact]
    public void Set_OptionLookingValue_AfterDoubleDash_IsStored()
    {
        var d = Project(json: "{}");
        Assert.Equal(0, Run(d, "set", "K", "--", "--yess").Code);
        Assert.Equal("--yess", Lines(Run(d, "get", "K").Out).Single());
    }

    [Fact]
    public void Set_KeepsCommentsInTheFile()
    {
        var d = Project(json: "{\n  // keep me\n  \"A\": \"1\"\n}");
        Assert.Equal(0, Run(d, "set", "B", "2").Code);
        Assert.Contains("// keep me", ReadSecrets());
    }

    [Fact]
    public void Set_OnASection_IsRefused()
    {
        var r = Run(Project(json: """{"Db":{"Host":"h"}}"""), "set", "Db", "x");
        Assert.Equal(1, r.Code);
        Assert.Contains("section", r.Err);
    }

    [Theory]
    [InlineData]
    [InlineData("K")]
    [InlineData("K", "v", "extra")]
    public void Set_WrongArguments_AreUsageErrors(params string[] args) =>
        Assert.Equal(2, Run(Project(json: "{}"), ["set", .. args]).Code);

    // ---- set on a project without a UserSecretsId ----------------------------------------------------

    [Fact]
    public void Set_NoId_NotInteractive_NeedsYes_AndChangesNothing()
    {
        var d = Project(id: null);
        var csproj = File.ReadAllText(Path.Combine(d, "App.csproj"));
        var r = Run(d, "set", "K", "v");
        Assert.Equal(1, r.Code);
        Assert.Contains("--yes", r.Err);
        Assert.Equal(csproj, File.ReadAllText(Path.Combine(d, "App.csproj")));
    }

    [Fact]
    public void Set_NoId_WithYes_CreatesTheIdAndTheSecret()
    {
        var d = Project(id: null);
        Assert.Equal(0, Run(d, "set", "K", "v", "--yes").Code);
        Assert.Contains("<UserSecretsId>", File.ReadAllText(Path.Combine(d, "App.csproj")));
        Assert.Equal("v", Lines(Run(d, "get", "K").Out).Single());
    }

    [Fact]
    public void Set_NoId_Interactive_AsksFirst()
    {
        var no = Project("No", id: null);
        Assert.Equal(1, Run(no, "n\n", true, "set", "K", "v").Code);
        Assert.DoesNotContain("<UserSecretsId>", File.ReadAllText(Path.Combine(no, "No.csproj")));

        var yes = Project("Yes", id: null);
        Assert.Equal(0, Run(yes, "y\n", true, "set", "K", "v").Code);
        Assert.Contains("<UserSecretsId>", File.ReadAllText(Path.Combine(yes, "Yes.csproj")));
    }

    [Fact]
    public void Set_NoId_ValueFromStdin_CannotAsk_EvenWhenInteractive()
    {
        var d = Project(id: null);
        var r = Run(d, "v\n", true, "set", "K", "-");
        Assert.Equal(1, r.Code);
        Assert.DoesNotContain("<UserSecretsId>", File.ReadAllText(Path.Combine(d, "App.csproj")));
    }

    // ---- remove --------------------------------------------------------------------------------------

    [Theory]
    [InlineData("remove")]
    [InlineData("rm")]
    public void Remove_DeletesTheKey(string verb)
    {
        var d = Project(json: """{"A":"1","B":"2"}""");
        Assert.Equal(0, Run(d, verb, "A").Code);
        Assert.Equal(["B"], Lines(Run(d, "list").Out));
    }

    [Fact]
    public void Remove_Missing_And_Section_AreExit1()
    {
        var d = Project(json: """{"Db":{"Host":"h"}}""");
        Assert.Equal(1, Run(d, "remove", "Nope").Code);
        var section = Run(d, "remove", "Db");
        Assert.Equal(1, section.Code);
        Assert.Contains("section", section.Err);
    }

    // ---- init ----------------------------------------------------------------------------------------

    [Fact]
    public void Init_WithYes_AddsAnId_AndPrintsIt_AndIsRepeatable()
    {
        var d = Project(id: null);
        var first = Run(d, "init", "--yes");
        Assert.Equal(0, first.Code);
        var id = Lines(first.Out).Single();
        Assert.True(Guid.TryParse(id, out _));
        Assert.Contains(id, File.ReadAllText(Path.Combine(d, "App.csproj")));

        var csproj = File.ReadAllText(Path.Combine(d, "App.csproj"));
        var second = Run(d, "init");
        Assert.Equal(0, second.Code);
        Assert.Equal(id, Lines(second.Out).Single());
        Assert.Equal(csproj, File.ReadAllText(Path.Combine(d, "App.csproj")));
    }

    [Fact]
    public void Init_CustomId_IsUsed_AndConflictsAreRefused()
    {
        var d = Project(id: null);
        Assert.Equal("shared-store", Lines(Run(d, "init", "--id", "shared-store", "--yes").Out).Single());
        Assert.Contains("shared-store", File.ReadAllText(Path.Combine(d, "App.csproj")));
        Assert.Equal(1, Run(d, "init", "--id", "other").Code);
    }

    [Theory]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("..")]
    public void Init_RefusesIdsThatCannotBeFolderNames(string id)
    {
        var d = Project(id: null);
        Assert.Equal(1, Run(d, "init", "--id", id, "--yes").Code);
        Assert.DoesNotContain("<UserSecretsId>", File.ReadAllText(Path.Combine(d, "App.csproj")));
    }

    [Fact]
    public void Init_NotInteractive_NeedsYes_Interactive_Asks()
    {
        var no = Project("No", id: null);
        Assert.Equal(1, Run(no, "init").Code);
        Assert.Equal(1, Run(no, "n\n", true, "init").Code);
        Assert.DoesNotContain("<UserSecretsId>", File.ReadAllText(Path.Combine(no, "No.csproj")));
        Assert.Equal(0, Run(no, "y\n", true, "init").Code);
        Assert.Contains("<UserSecretsId>", File.ReadAllText(Path.Combine(no, "No.csproj")));
    }

    // ---- path ----------------------------------------------------------------------------------------

    [Fact]
    public void Path_PrintsTheSecretsFileLocation_AndNeedsAnId()
    {
        var r = Run(Project(), "path");
        Assert.Equal(0, r.Code);
        Assert.Equal(SecretsFile(), Lines(r.Out).Single());
        Assert.Equal(1, Run(Project("Other", id: null), "path").Code);
    }

    // ---- choosing the project ------------------------------------------------------------------------

    [Fact]
    public void SeveralProjects_AskForAChoice_AndProjectOptionPicksOne()
    {
        var sol = Dir("sol");
        var a = Path.Combine(sol, "A");
        var b = Path.Combine(sol, "B");
        Directory.CreateDirectory(a);
        Directory.CreateDirectory(b);
        File.WriteAllText(Path.Combine(a, "A.csproj"), "<Project><PropertyGroup><UserSecretsId>id-a</UserSecretsId></PropertyGroup></Project>");
        File.WriteAllText(Path.Combine(b, "B.csproj"), "<Project><PropertyGroup><UserSecretsId>id-b</UserSecretsId></PropertyGroup></Project>");

        var ambiguous = Run(sol, "list");
        Assert.Equal(1, ambiguous.Code);
        Assert.Contains("A", ambiguous.Err);
        Assert.Contains("B", ambiguous.Err);

        Assert.Equal(0, Run(sol, "set", "K", "from-a", "-p", Path.Combine(a, "A.csproj")).Code);
        Assert.Equal(0, Run(sol, "set", "K", "from-b", "--project", b).Code);
        Assert.Equal("from-a", Lines(Run(sol, "get", "K", "-p", a).Out).Single());
        Assert.Equal("from-b", Lines(Run(sol, "get", "K", "--project=" + b).Out).Single());
    }

    [Fact]
    public void ProjectOption_Problems_AreExit1()
    {
        var d = Project();
        Assert.Equal(1, Run(d, "list", "-p", Path.Combine(_root, "missing")).Code);
        var notAProject = Path.Combine(d, "notes.txt");
        File.WriteAllText(notAProject, "x");
        Assert.Equal(1, Run(d, "list", "-p", notAProject).Code);
        Assert.Equal(1, Run(Dir("empty"), "list").Code);
    }

    [Fact]
    public void BrokenSecretsFile_IsReported_AndNotTouched()
    {
        var d = Project(json: "{ not json");
        var r = Run(d, "set", "K", "v");
        Assert.Equal(1, r.Code);
        Assert.Contains("secrets.json", r.Err);
        Assert.Equal("{ not json", ReadSecrets());
    }
}
