# dsm

A terminal UI for managing .NET [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets)
across a whole solution. Run it in a folder with a `.sln`/`.slnx` (or a `.csproj`), pick a project, and edit its
secrets one by one or as the raw `secrets.json`.

> Early version, personal project. The core logic is unit tested; the interface is newer and has had less use.

## Features

- **Finds every project** in the solution and shows its secrets. A project without a `UserSecretsId` gets one
  only after you confirm; `dsm` then adds it to the `.csproj`.
- **Edits the real file.** `secrets.json` is changed with small text patches, so **comments, indentation,
  nesting and line endings are kept**. Nested files stay nested, numbers stay numbers, booleans stay booleans.
  If an edit can't be applied without risking the rest of the file, nothing is written and you are told.
- **Typed values.** Add objects and arrays step by step (text, number, true/false, date, date-time, object, array)
  and every value is checked as you type it. Editing an existing value keeps its type.
- **Raw JSON editor** with select, cut, copy, paste, undo, find and replace. It shows the file exactly as written.
- **Azure App Service export.** Turns a project's secrets into the JSON for *Environment variables > Advanced edit*,
  for Linux (`__` separators, 64-character names) or Windows (`:` separators), and asks before continuing if any
  name is skipped or flagged. The output is plain text.
- **`.env` import and export**, value masking, key filter, copy key.
- **Themes.** Catppuccin (Mocha, Macchiato, Frappe, Latte) on your terminal's own background, or your terminal's
  own palette.

## Install

Download the archive for your system from the [Releases](../../releases) page and extract it. It holds two files,
`dsm` (`dsm.exe` on Windows) and a small native library (`libonigwrap`) that must stay in the same folder, so put
that folder on your `PATH` rather than copying `dsm` alone. Each release has a `SHA256SUMS` file.

| System | Archive |
|---|---|
| Windows x64 | `dsm-<version>-win-x64.zip` |
| Linux x64 | `dsm-<version>-linux-x64.tar.gz` |
| macOS Apple silicon | `dsm-<version>-osx-arm64.tar.gz` |

The binaries are not code-signed. macOS may block a downloaded binary until you run
`xattr -d com.apple.quarantine dsm`, and Windows SmartScreen may show a warning. No Intel Mac, ARM Linux or
ARM Windows build is published yet.

## Use

```
dsm [folder] [--theme <name>] [--mask | --no-mask]
dsm --help
dsm --version
```

`folder` defaults to the current directory. Themes: `catppuccin` (default, picks Mocha or Latte from your
terminal's background), `mocha`, `macchiato`, `frappe`, `latte`, `terminal`, `classic`. Values start masked;
`--no-mask` starts them visible.

| Key | Action |
|---|---|
| `Tab`, `←` / `→` | Switch between projects and secrets |
| `n` | New typed value (object, array, ...) |
| `+` | Add an item to the selected array |
| `a` | Add a text secret |
| `e` / `d` | Edit / delete the selected secret |
| `r` | Show or hide values |
| `J` | Raw JSON editor |
| `/` | Filter keys |
| `c` | Copy the selected key |
| `I` / `X` | Import / export a `.env` file |
| `A` | Export to Azure App Service |
| `q` | Quit |

In the raw editor: `F2` or `Ctrl+W` find, `F3` find next, `F4` or `Ctrl+R` replace all, and the usual
`Ctrl+A/X/C/V/Z`.

Secrets are read and written where `dotnet user-secrets` keeps them: `~/.microsoft/usersecrets/<id>/secrets.json`
on macOS and Linux, `%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json` on Windows.

## Build from source

Needs the .NET 11 SDK.

```
dotnet test Dsm.slnx
dotnet run --project src/Dsm -- <folder>
dotnet publish src/Dsm -c Release     # native AOT
```

Native AOT needs a C/C++ toolchain for the OS you build on (clang and zlib on Linux, the Xcode command line tools
on macOS, the Visual Studio C++ build tools on Windows), and can't be cross-compiled between operating systems.

## Releases

Pushing a tag such as `v0.1.0` runs the `release` workflow: it tests and builds the three binaries, then publishes
a GitHub Release with the archives and checksums. A tag with a dash (`v0.2.0-rc1`) becomes a pre-release. Running the
workflow by hand from the Actions tab builds the archives as downloadable artifacts without creating a release.

The `build` workflow runs the tests and an AOT publish on every push and pull request.

## License

Not chosen yet.
