using Dsm.Core;

namespace Dsm.Tests;

public class UserSecretsPathTests
{
    [Fact]
    public void Windows_UsesAppData_UserSecretsFolder() =>
        Assert.Equal(Path.Combine("AppData", "Microsoft", "UserSecrets"), SecretsDocument.DefaultRoot(true, "AppData", "Home"));

    [Fact]
    public void Unix_UsesHome_DotMicrosoft() =>
        Assert.Equal(Path.Combine("Home", ".microsoft", "usersecrets"), SecretsDocument.DefaultRoot(false, "AppData", "Home"));

    [Fact]
    public void PathFor_AppendsIdAndFileName() =>
        Assert.Equal(Path.Combine("R", "abc", "secrets.json"), SecretsDocument.PathFor("abc", "R"));
}
