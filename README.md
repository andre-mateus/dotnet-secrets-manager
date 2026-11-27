# dsm

[![build](https://github.com/andre-mateus/dotnet-secrets-manager/actions/workflows/build.yml/badge.svg)](https://github.com/andre-mateus/dotnet-secrets-manager/actions/workflows/build.yml)
![made with AI assistance](https://img.shields.io/badge/made%20with-AI%20assistance-8a2be2)
![tested live](https://img.shields.io/badge/tested%20live-Windows%20x64%20%7C%20Windows%20Arm64%20%7C%20macOS%20Arm64-brightgreen)

A terminal UI for managing .NET [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets)
across a whole solution. Run it in a folder with a `.sln`/`.slnx` (or a `.csproj`), pick a project, and edit its
secrets one by one or as the raw `secrets.json`.

## Status and disclaimer

> **Made with AI-assisted tools.** This tool was written with the help of an AI coding assistant (Claude Code, by
> Anthropic), under its author's direction. It is an early, personal project that edits files holding secrets:
> read what it does before trusting it with real ones, and keep a copy of anything you can't recreate.

How much each platform has been checked:

| Platform | Built and unit tested in CI | Run by hand |
|---|---|---|
| Windows x64 | yes | yes |
| Windows Arm64 | yes | yes |
| macOS Arm64 (Apple silicon) | yes | yes |
| macOS Intel, Linux x64/Arm64 (glibc), Alpine x64/Arm64 | yes | **not yet** |

Every push and pull request builds the native binary and runs the whole test suite on each of the eight platforms,
so a binary only exists if the tests passed on that platform. "Run by hand" means the interface was used on a real
machine; the unit tests cover the logic (files, formats, commands, themes) but not the terminal interface.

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
- **Themes.** By default dsm uses your terminal's own colours, so your terminal's theme restyles it. Built-in themes:
  Catppuccin, Dracula, Tokyo Night, Solarized, Gruvbox, Nord, One Dark and Rose Pine (see [Themes](#themes)), and you
  can define your own in `settings.json`.

## Screenshots

All of these are the real app running on a made-up solution (`docs/demo`, with placeholder values only).

![Browsing a solution, revealing values, editing one and adding another](docs/images/workflow-tour.gif)

| | |
|---|---|
| ![Editing a number](docs/images/03-edit.png) | ![The raw secrets.json, comments kept](docs/images/04-raw-editor.png) |
| Editing a value keeps its type (a number stays a number). | The raw editor shows the file as written, comments included. |
| ![Azure App Service export](docs/images/05-azure-export.png) | ![Choosing a theme](docs/images/06-settings.png) |
| The Azure export, ready to paste into *Advanced edit*. | The settings screen, with 20 built-in themes. |

The raw editor, then the Azure export with its warnings (a name over Linux's 64 characters is skipped, a reserved
`WEBSITE_` name is flagged and you decide):

![Raw editor, then an Azure export with warnings](docs/images/workflow-raw-and-azure.gif)

Themes follow your terminal's colours by default, or paint their own. A few of the built-in ones:

![Cycling through eight themes](docs/images/themes.gif)

| | | |
|---|---|---|
| ![Catppuccin Mocha](docs/images/theme-mocha.png) | ![Catppuccin Latte](docs/images/theme-latte.png) | ![Dracula](docs/images/theme-dracula.png) |
| `mocha` | `latte` | `dracula` |
| ![Tokyo Night](docs/images/theme-tokyo-night.png) | ![Solarized Light](docs/images/theme-solarized-light.png) | ![Gruvbox Dark](docs/images/theme-gruvbox-dark.png) |
| `tokyo-night` | `solarized-light` | `gruvbox-dark` |
| ![Nord](docs/images/theme-nord.png) | ![Rosé Pine Dawn](docs/images/theme-rose-pine-dawn.png) | |
| `nord` | `rose-pine-dawn` | |

## Install

Download the archive for your system from the [Releases](../../releases) page and extract it. It holds two files,
`dsm` (`dsm.exe` on Windows) and a small native library (`libonigwrap`) that must stay in the same folder, so put
that folder on your `PATH` rather than copying `dsm` alone. Each release has a `SHA256SUMS` file.

| System | Archive |
|---|---|
| Windows 10/11 x64 | `dsm-<version>-win-x64.zip` |
| Windows 11 on Arm | `dsm-<version>-win-arm64.zip` |
| Linux x64 (glibc) | `dsm-<version>-linux-x64.tar.gz` |
| Linux Arm64 (glibc) | `dsm-<version>-linux-arm64.tar.gz` |
| Alpine Linux x64 (musl) | `dsm-<version>-linux-musl-x64.tar.gz` |
| Alpine Linux Arm64 (musl) | `dsm-<version>-linux-musl-arm64.tar.gz` |
| macOS Apple silicon | `dsm-<version>-osx-arm64.tar.gz` |
| macOS Intel | `dsm-<version>-osx-x64.tar.gz` |

These are the platforms .NET 11 supports. The glibc Linux builds are made on Ubuntu 24.04, so they need glibc 2.39
or newer (Ubuntu 24.04 and 26.04, Debian 13, RHEL 10, Fedora). Ubuntu 22.04, RHEL 8 and RHEL 9 are not supported. Check with `uname -m` and, on Linux,
`ldd --version` (musl says so) if you are unsure which one you have. 32-bit builds are not published.

The binaries are not code-signed, and Windows SmartScreen may show a warning.

**macOS:** a binary downloaded with a browser is quarantined, and macOS refuses to run it ("dsm cannot be opened
because the developer cannot be verified", or "killed"). After extracting, remove the quarantine flag from the whole
folder, so the native library is cleared too:

```
xattr -dr com.apple.quarantine <folder you extracted to>
```

This is needed once per download. Downloading with `curl` or `gh release download` doesn't set the flag.

## Use

```
dsm [folder] [--theme <name>] [--mask | --no-mask]
dsm --help
dsm --version
```

`folder` defaults to the current directory. `--theme` picks the colours, one of the [themes](#themes) below or a theme
you define in `settings.json`; the flag overrides the settings file. Values start masked; `--no-mask` starts them
visible.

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
| `S` | Settings (the theme) |
| `q` | Quit |

In the raw editor (and the other multi-line editors): `Ctrl+S` save, `Esc` cancel, `F2` or `Ctrl+W` find, `F3` find
next, `F4` or `Ctrl+R` replace all, and the usual `Ctrl+A/X/C/V/Z`. In a one-line box and in lists, `Enter` confirms.

The Azure export and `c` put text on the system clipboard. Set `DSM_NO_CLIPBOARD=1` to stop `dsm` from ever touching it.

## Settings

An optional `settings.json`: `~/.config/dsm/settings.json` (or `$XDG_CONFIG_HOME/dsm/settings.json`) on macOS and
Linux, `%APPDATA%\dsm\settings.json` on Windows. Comments and trailing commas are allowed. With no file you get the
defaults, and a mistake in it never stops dsm: the problem is shown on the status line and that part falls back to its
default.

```jsonc
{
  "theme": "terminal",          // a built-in theme, or one defined below; --theme overrides it
  "background": "terminal",     // "terminal": plain areas use your terminal's background (a tint, glass or transparency
                                //   shows through). "theme": paint the theme's own background instead (no effect on the
                                //   terminal and classic themes)
  "themes": {                   // your own themes (optional)
    "mine": {
      "extends": "mocha",       // start from any palette theme in the list below...
      "colors": { "accent": "#89b4fa", "selection": "#cba6f7" }   // ...and change only what you want
    }
  }
}
```

Press `S` in the UI to choose the theme from a list. The choice is saved to this file (its comments are kept; a file
that is not valid JSON is never overwritten) and used the next time dsm starts. The `background` setting is only
edited in the file.

A theme has nine colours, each `#rrggbb`: `background`, `text`, `subtle`, `muted`, `field`, `accent`, `selection`,
`hotkey` and `error`. Without `extends`, give all nine.

## Themes

| Theme | What it is |
|---|---|
| `terminal` | **The default.** Your terminal's own 16 colours, so whatever theme your terminal uses restyles dsm. |
| `mocha`, `macchiato`, `frappe` | Catppuccin Mocha, Macchiato and Frappé (dark). |
| `latte` | Catppuccin Latte (light). |
| `dracula` | Dracula |
| `tokyo-night`, `tokyo-night-storm`, `tokyo-night-day` | Tokyo Night: night, storm, and the light day variant. |
| `solarized-dark`, `solarized-light` | Solarized |
| `gruvbox-dark`, `gruvbox-light` | Gruvbox (medium contrast) |
| `nord` | Nord |
| `one-dark` | One Dark |
| `rose-pine`, `rose-pine-moon`, `rose-pine-dawn` | Rosé Pine: main, moon, and the light dawn variant. |
| `classic` | Terminal.Gui's own look. |

No theme is picked for you from the terminal's background; `terminal` is the only one that follows the terminal. All but
`terminal` and `classic` are true-colour palettes with the theme's official colours (they need a terminal with
true-colour support). They draw on your terminal's own background by default; set `"background": "theme"` in
`settings.json` to paint the theme's background instead.

## Commands for scripts

A command word first runs without the UI. The verbs and `-p/--project` follow `dotnet user-secrets`.

```
dsm list   [-p <project>] [--values] [--json]
dsm get    <key>
dsm set    <key> <value|-> [--type text|number|bool|date|datetime] [--json <json>] [--yes]
dsm remove <key>              # alias: rm
dsm init   [--id <id>] [--yes]
dsm path

dsm export env   [-o <file>] [--yes]
dsm export azure --target linux|windows [--slot] [-o <file>] [--yes]
dsm import env   <file|-> [--yes]
```

- `-p` is a `.csproj` or a folder (default: the current folder). A folder with several projects needs `-p`.
- `list` shows keys only, as the UI does; add `--values` to see values. `--json` prints an array of keys, or an object
  with `--values`.
- `set` checks the value against the existing one (a number stays a number, an array of dates takes dates). For a new
  key, `--type` picks the type and `--json '{"a":["x"]}'` creates an object or array.
- Pass `-` as the value to read it from stdin, so it doesn't end up in your shell history or the process list:
  `printf %s "$TOKEN" | dsm set Api:Token -`.
- Edits keep comments and layout, like the UI. Data goes to stdout, messages to stderr. Exit codes: `0` ok, `1` failed or
  not found, `2` wrong usage.
- `set` and `init` change the project when it has no `UserSecretsId`: they ask first when run in a terminal, and
  need `--yes` otherwise.
- `export` prints to stdout so it can be piped; `-o <file>` writes a file instead, readable by its owner only on
  macOS and Linux (it holds secrets in plain text), and asks before overwriting (or needs `--yes`).
  `export env` writes `KEY="value"` lines (`a:b` becomes `a__b`).
- `export azure` produces the JSON for *Environment variables > Advanced edit*, with the same rules as the UI. Names
  that are skipped or flagged are listed on stderr; it asks whether to continue in a terminal, and needs `--yes` when
  there is none.
- `import env` reads a `.env` file (or stdin with `-`); existing keys are overwritten, and nothing is saved if any
  line cannot be applied.

Secrets are read and written where `dotnet user-secrets` keeps them: `~/.microsoft/usersecrets/<id>/secrets.json`
on macOS and Linux, `%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json` on Windows.

## Build from source

Needs the .NET 11 SDK.

```
dotnet test Dsm.slnx
dotnet run --project src/Dsm -- <folder>
dotnet publish src/Dsm -c Release     # native AOT
```

Code layout: `src/Dsm.Core` is the logic (secrets files, projects, export formats) with no UI or CLI dependency,
`src/Dsm.Cli` holds the script commands (built on `System.CommandLine`), `src/Dsm.Themes` holds the colour themes
(palettes as plain data, and the code that turns them into Terminal.Gui colours), and `src/Dsm` is the terminal UI
(Terminal.Gui) and the entry point that ties them together.

Native AOT needs a C/C++ toolchain for the OS you build on (clang and zlib on Linux, the Xcode command line tools
on macOS, the Visual Studio C++ build tools on Windows), and can't be cross-compiled between operating systems.

## Releases

Pushing a tag such as `v0.1.0` runs the `release` workflow: it tests and builds the three binaries, then publishes
a GitHub Release with the archives and checksums. A tag with a dash (`v0.2.0-rc1`) becomes a pre-release. Running the
workflow by hand from the Actions tab builds the archives as downloadable artifacts without creating a release.

The `build` workflow runs the tests and an AOT publish on every push and pull request.

## License

Not chosen yet.
