using System.Text.Json.Nodes;
using Dsm.Core;

namespace Dsm.Tests;

public sealed class TransferCommandsTests : CommandFixture
{
    const string Typical = """{"Db":{"Host":"h"},"K":"a\"b"}""";

    static string[] AzureNames(string json) => Json(json).AsArray().Select(i => (string)i!["name"]!).ToArray();

    // ---- help ----------------------------------------------------------------------------------------

    [Fact]
    public void Help_ListsExportAndImport()
    {
        var d = Project();
        var top = Run(d, "--help");
        Assert.Contains("export", top.Out);
        Assert.Contains("import", top.Out);
        var export = Run(d, "export", "--help");
        Assert.Equal(0, export.Code);
        Assert.Contains("azure", export.Out);
        Assert.Contains("env", export.Out);
    }

    // ---- export env ----------------------------------------------------------------------------------

    [Fact]
    public void ExportEnv_PrintsEnvLines_WithDoubleUnderscore_AndEscapes()
    {
        var r = Run(Project(json: Typical), "export", "env");
        Assert.Equal(0, r.Code);
        Assert.Contains("Db__Host=\"h\"", r.Out);
        Assert.Contains("K=\"a\\\"b\"", r.Out);
        Assert.Empty(r.Err);
    }

    [Fact]
    public void ExportEnv_ProjectWithoutId_Fails() => Assert.Equal(1, Run(Project(id: null), "export", "env").Code);

    [Fact]
    public void ExportEnv_Out_WritesAFile_OwnerOnly_AndNothingOnStdout()
    {
        var d = Project(json: Typical);
        var r = Run(d, "export", "env", "--out", "secrets.env");
        Assert.Equal(0, r.Code);
        Assert.Empty(r.Out);
        var file = Path.Combine(d, "secrets.env");
        Assert.Contains("Db__Host=\"h\"", File.ReadAllText(file));
        if (!OperatingSystem.IsWindows())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file));
    }

    [Fact]
    public void ExportEnv_Out_ExistingFile_NeedsYesOrAnAnswer()
    {
        var d = Project(json: Typical);
        var file = Path.Combine(d, "out.env");
        File.WriteAllText(file, "old");

        Assert.Equal(1, Run(d, "export", "env", "-o", "out.env").Code);
        Assert.Equal("old", File.ReadAllText(file));

        Assert.Equal(1, Run(d, "n\n", true, "export", "env", "-o", "out.env").Code);
        Assert.Equal("old", File.ReadAllText(file));

        Assert.Equal(0, Run(d, "y\n", true, "export", "env", "-o", "out.env").Code);
        Assert.Contains("K=", File.ReadAllText(file));

        File.WriteAllText(file, "old");
        Assert.Equal(0, Run(d, "export", "env", "-o", "out.env", "--yes").Code);
        Assert.Contains("K=", File.ReadAllText(file));
    }

    // ---- export azure --------------------------------------------------------------------------------

    [Fact]
    public void ExportAzure_Linux_UsesDoubleUnderscore_AndIsPlainJson()
    {
        var r = Run(Project(json: """{"Db":{"Host":"h","Port":5432},"L":["a","b"]}"""), "export", "azure", "--target", "linux");
        Assert.Equal(0, r.Code);
        Assert.Equal(["Db__Host", "Db__Port", "L__0", "L__1"], AzureNames(r.Out));
        Assert.All(Json(r.Out).AsArray(), i => Assert.False((bool)i!["slotSetting"]!));
        Assert.Empty(r.Err);
    }

    [Fact]
    public void ExportAzure_Windows_KeepsColons_AndSlotMarksEverySetting()
    {
        var r = Run(Project(json: """{"Db":{"Host":"h"}}"""), "export", "azure", "-t", "windows", "--slot");
        Assert.Equal(["Db:Host"], AzureNames(r.Out));
        Assert.True((bool)Json(r.Out)[0]!["slotSetting"]!);
    }

    [Fact]
    public void ExportAzure_NeedsAValidTarget()
    {
        var d = Project(json: Typical);
        Assert.Equal(2, Run(d, "export", "azure").Code);
        Assert.Equal(2, Run(d, "export", "azure", "--target", "mac").Code);
    }

    [Fact]
    public void ExportAzure_Notes_NeedAYes_WhenThereIsNoTerminal()
    {
        var d = Project(json: """{"WEBSITE_X":"1","ok":"2","A-B":"3"}""");
        var refused = Run(d, "export", "azure", "--target", "linux");
        Assert.Equal(1, refused.Code);
        Assert.Empty(refused.Out);
        Assert.Contains("SKIPPED", refused.Err);
        Assert.Contains("WARNING", refused.Err);
        Assert.Contains("--yes", refused.Err);

        var accepted = Run(d, "export", "azure", "--target", "linux", "--yes");
        Assert.Equal(0, accepted.Code);
        Assert.Equal(["WEBSITE_X", "ok"], AzureNames(accepted.Out));
        Assert.Contains("SKIPPED", accepted.Err); // still reported
    }

    [Fact]
    public void ExportAzure_Notes_AreAsked_WhenThereIsATerminal()
    {
        var d = Project(json: """{"ok":"2","A-B":"3"}""");
        var no = Run(d, "n\n", true, "export", "azure", "-t", "linux");
        Assert.Equal(1, no.Code);
        Assert.Empty(no.Out);
        Assert.Contains("cancelled", no.Err);

        var yes = Run(d, "y\n", true, "export", "azure", "-t", "linux");
        Assert.Equal(0, yes.Code);
        Assert.Equal(["ok"], AzureNames(yes.Out));
    }

    [Fact]
    public void ExportAzure_CleanExport_NeverAsks()
    {
        var r = Run(Project(json: """{"ok":"2"}"""), "", true, "export", "azure", "-t", "linux");
        Assert.Equal(0, r.Code);
        Assert.DoesNotContain("[y/N]", r.Err);
    }

    [Fact]
    public void ExportAzure_Out_WritesTheFile()
    {
        var d = Project(json: """{"ok":"2"}""");
        var r = Run(d, "export", "azure", "-t", "linux", "-o", "azure.json");
        Assert.Equal(0, r.Code);
        Assert.Empty(r.Out);
        Assert.Equal(["ok"], AzureNames(File.ReadAllText(Path.Combine(d, "azure.json"))));
    }

    [Fact]
    public void ExportAzure_NoSecrets_IsAnEmptyArray()
    {
        var r = Run(Project(json: "{}"), "export", "azure", "-t", "linux");
        Assert.Equal(0, r.Code);
        Assert.Empty(Json(r.Out).AsArray());
    }

    // ---- import env ----------------------------------------------------------------------------------

    [Fact]
    public void ImportEnv_ReadsAFile_RelativeToTheWorkingFolder_AndOverwrites()
    {
        var d = Project(json: """{"K1":"old"}""");
        File.WriteAllText(Path.Combine(d, "in.env"), "# comment\n\nK1=\"new\"\nDb__Host=h\n");
        var r = Run(d, "import", "env", "in.env");
        Assert.Equal(0, r.Code);
        Assert.Contains("Imported 2", r.Err);
        Assert.Equal("new", Lines(Run(d, "get", "K1").Out).Single());
        Assert.Equal("h", Lines(Run(d, "get", "Db:Host").Out).Single());
    }

    [Fact]
    public void ImportEnv_ReadsStdin_WithDash()
    {
        var d = Project(json: "{}");
        Assert.Equal(0, Run(d, "A=1\nB=2\n", false, "import", "env", "-").Code);
        Assert.Equal(["A = 1", "B = 2"], Lines(Run(d, "list", "--values").Out));
    }

    [Fact]
    public void ImportEnv_KeepsCommentsInTheSecretsFile()
    {
        var d = Project(json: "{\n  // keep me\n  \"A\": \"1\"\n}");
        Assert.Equal(0, Run(d, "B=2\n", false, "import", "env", "-").Code);
        Assert.Contains("// keep me", ReadSecrets());
    }

    [Fact]
    public void ImportEnv_Problems_AreExit1_AndChangeNothing()
    {
        var d = Project(json: """{"E":[]}""");
        var before = ReadSecrets();

        Assert.Equal(1, Run(d, "import", "env", "missing.env").Code);
        Assert.Equal(1, Run(d, "# only a comment\n", false, "import", "env", "-").Code);

        var conflict = Run(d, "A=1\nE=x\n", false, "import", "env", "-"); // E is an empty array: cannot be replaced
        Assert.Equal(1, conflict.Code);
        Assert.Equal(before, ReadSecrets()); // A was not saved either: all or nothing
    }

    [Fact]
    public void ImportEnv_ProjectWithoutId_AsksOrNeedsYes_AndNeverAsksOnStdin()
    {
        var no = Project("No", id: null);
        Assert.Equal(1, Run(no, "A=1\n", false, "import", "env", "-").Code);
        Assert.Equal(1, Run(no, "A=1\n", true, "import", "env", "-").Code); // stdin is the data: cannot answer
        Assert.DoesNotContain("<UserSecretsId>", File.ReadAllText(Path.Combine(no, "No.csproj")));

        Assert.Equal(0, Run(no, "A=1\n", false, "import", "env", "-", "--yes").Code);
        Assert.Contains("<UserSecretsId>", File.ReadAllText(Path.Combine(no, "No.csproj")));

        var fromFile = Project("FromFile", id: null);
        File.WriteAllText(Path.Combine(fromFile, "in.env"), "A=1\n");
        Assert.Equal(0, Run(fromFile, "y\n", true, "import", "env", "in.env").Code);
    }

    // ---- both directions -----------------------------------------------------------------------------

    [Fact]
    public void ExportThenImport_CopiesSecretsBetweenProjects()
    {
        var a = Project("A", "id-a", """{"Db":{"Host":"h","Pass":"p w=d"},"K":"a\"b","N":5}""");
        var b = Project("B", "id-b", "{}");
        var env = Path.Combine(Root, "copy.env");

        Assert.Equal(0, Run(a, "export", "env", "-o", env).Code);
        Assert.Equal(0, Run(b, "import", "env", env).Code);

        Assert.Equal(Run(a, "list", "--values").Out, Run(b, "list", "--values").Out);
    }
}
