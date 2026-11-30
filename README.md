# 🔐 dsm

**Your .NET user-secrets, tamed.** One friendly terminal app to see, edit and ship the secrets of a whole solution,
without hunting for `secrets.json` files or fighting `dotnet user-secrets set` one key at a time.

[![build](https://github.com/andre-mateus/dotnet-secrets-manager/actions/workflows/build.yml/badge.svg)](https://github.com/andre-mateus/dotnet-secrets-manager/actions/workflows/build.yml)
![made with AI assistance](https://img.shields.io/badge/made%20with-AI%20assistance-8a2be2)
![tested live](https://img.shields.io/badge/tested%20live-Windows%20x64%20%7C%20Windows%20Arm64%20%7C%20macOS%20Arm64-brightgreen)

![Browsing a solution, revealing values, editing one and adding another](docs/images/workflow-tour.gif)

> 🧪 **Heads up:** dsm was built with AI-assisted tools and is a young, personal project that edits files holding
> secrets. It is carefully tested, but read [how much to trust it](#-how-much-to-trust-it) before pointing it at
> secrets you can't recreate.

## ✨ Why you might like it

- 🗂️ **It finds every project** in your solution and shows each one's secrets. Run `dsm` in a folder with a
  `.sln`, `.slnx` or `.csproj` and you're in.
- 🧼 **It leaves your files the way you wrote them.** Comments, indentation, nesting (`{ "A": { "B": 1 } }` versus
  `"A:B": 1`) and line endings all survive. Numbers stay numbers and booleans stay booleans. If an edit can't be made
  safely, nothing is written and you're told why.
- 🧱 **Typed values.** Build objects and arrays step by step (text, number, true/false, date, date-time, object, array);
  every value is checked as you type it.
- 📝 **A real raw editor.** Select, cut, copy, paste, undo, find and replace, showing the file exactly as it is on disk,
  with **syntax highlighting in your theme's colours**.
- ☁️ **Azure export in a few keystrokes.** Turns a project's secrets into the JSON for *App Service > Environment variables >
  Advanced edit*, for Linux or Windows, and checks the rules for you (64-character Linux names, reserved prefixes).
- 📦 **`.env` import and export**, value masking, key filter.
- 🎨 **19 themes**, or use your terminal's own colours. Make your own in a small JSON file.
- 🙋 **Asks before it does anything surprising.** A project with no `UserSecretsId` only gets one after you say yes.
- 🤖 **Scriptable.** Everything useful is also a plain command, so scripts, CI and AI agents can use it
  ([details](#-for-scripts-ci-and-ai-agents)).

## 🚀 Quick start

1. **Download** the archive for your system from the [Releases](../../releases) page and unzip it
   ([which one?](#-install)). Put the folder on your `PATH`.
2. **Go to your solution** and run it:

   ```
   cd path/to/your/solution
   dsm
   ```

3. **Press the keys at the bottom of the screen.** `r` shows the values, `e` edits one, `a` adds one, `q` quits.
   That's the whole learning curve.

## 🎬 See it in action

All of these are the real app running on a made-up solution (see [`docs/demo`](docs/demo), placeholder values only).

**Editing values**: a number stays a number, and the raw file keeps its comments.

| | |
|---|---|
| ![Editing a number](docs/images/03-edit.png) | ![The raw secrets.json, comments kept](docs/images/04-raw-editor.png) |
| Edit a value and it keeps its type. | The raw editor shows the file as written, comments included. |

**Colour-coded JSON**: the raw editor, the typed-value preview and the Azure export colour property names, numbers,
`true`/`false`/`null` and comments with *your theme's* colours. If a theme's colour would be hard to read on its editor
background, that kind of text just stays plain, so no theme can make the JSON unreadable (look at `true` in Latte, or the
names in Tokyo Night Day).

| | | |
|---|---|---|
| ![Raw editor in Latte](docs/images/raw-latte.png) | ![Raw editor in Dracula](docs/images/raw-dracula.png) | ![Raw editor in Tokyo Night Day](docs/images/raw-tokyo-night-day.png) |
| `latte` | `dracula` | `tokyo-night-day` |
| ![Raw editor in Solarized Light](docs/images/raw-solarized-light.png) | ![Raw editor in Gruvbox Dark](docs/images/raw-gruvbox-dark.png) | ![Raw editor in the terminal theme](docs/images/raw-terminal.png) |
| `solarized-light` | `gruvbox-dark` | `terminal` (your terminal's own colours) |

**Shipping to Azure**: a name over Linux's 64 characters is skipped, a reserved `WEBSITE_` name is flagged, and *you*
decide what happens next.

![Raw editor, then an Azure export with warnings](docs/images/workflow-raw-and-azure.gif)

| | |
|---|---|
| ![Azure App Service export](docs/images/05-azure-export.png) | ![Choosing a theme](docs/images/06-settings.png) |
| The Azure export, ready to paste into *Advanced edit*. | The settings screen, with 19 built-in themes. |

**Looking good**: by default dsm borrows your terminal's colours; or pick a theme.

![Cycling through eight themes](docs/images/themes.gif)

| | | |
|---|---|---|
| ![Catppuccin Mocha](docs/images/theme-mocha.png) | ![Catppuccin Latte](docs/images/theme-latte.png) | ![Dracula](docs/images/theme-dracula.png) |
| `mocha` | `latte` | `dracula` |
| ![Tokyo Night](docs/images/theme-tokyo-night.png) | ![Solarized Light](docs/images/theme-solarized-light.png) | ![Gruvbox Dark](docs/images/theme-gruvbox-dark.png) |
| `tokyo-night` | `solarized-light` | `gruvbox-dark` |
| ![Nord](docs/images/theme-nord.png) | ![Rosé Pine Dawn](docs/images/theme-rose-pine-dawn.png) | |
| `nord` | `rose-pine-dawn` | |

## ⌨️ Cheat sheet

```
dsm [folder] [--theme <name>] [--mask | --no-mask]
dsm --help
dsm --version
```

`folder` defaults to the current directory. Values start masked (`•••••`); `--no-mask` starts them visible, `r` toggles.

| Key | What it does |
|---|---|
| `Tab`, `←` / `→` | Switch between the project list and the secrets |
| `r` | Show or hide values |
| `e` / `d` | Edit / delete the selected secret |
| `a` | Add a text secret |
| `n` | New typed value (object, array, number, date, ...) |
| `+` | Add an item to the selected array |
| `J` | Raw JSON editor |
| `/` | Filter keys |
| `c` | Copy the selected key |
| `I` / `X` | Import / export a `.env` file |
| `A` | Export to Azure App Service |
| `S` | Settings (the theme) |
| `q` | Quit |

In the raw editor (and the other multi-line editors): `Ctrl+S` saves, `Esc` cancels, `F2` or `Ctrl+W` finds, `F3` finds
the next one, `F4` or `Ctrl+R` replaces all, and the usual `Ctrl+A/X/C/V/Z` work. In a one-line box and in lists,
`Enter` confirms.

📋 The Azure export and `c` put text on your system clipboard. Set `DSM_NO_CLIPBOARD=1` and dsm will never touch it.

## 🤖 For scripts, CI and AI agents

Most of what makes sense in a script is also a plain command. Nothing here opens the interface,
so it works in pipelines, cron jobs, and for AI coding agents that can run shell commands.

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

A few examples:

```
dsm list                                      # which keys exist? (values stay hidden)
dsm get Jwt:SigningKey                        # print one value
printf %s "$TOKEN" | dsm set Api:Token -      # set a secret without leaving it in your shell history
dsm set Features:Tags --json '["a","b"]'      # create an array
dsm export azure --target linux -o azure.json # the Azure Advanced edit JSON, owner-readable only
```

- `-p` is a `.csproj` or a folder (default: the current folder). A folder with several projects needs `-p`.
- `list` shows **keys only**, like the UI; add `--values` to see values. `--json` prints an array of keys, or an object
  with `--values`.
- `set` checks the value against the existing one (a number stays a number, an array of dates takes dates). For a new
  key, `--type` picks the type and `--json '{"a":["x"]}'` creates an object or array.
- Pass `-` as the value to read it from stdin, so it never shows up in your shell history or the process list.
- Edits keep comments and layout, just like the UI. Data goes to **stdout**, messages to **stderr**.
- **Exit codes:** `0` ok, `1` failed or not found, `2` wrong usage.
- `set` and `init` change the project when it has no `UserSecretsId`: they ask first when run in a terminal, and need
  `--yes` when there isn't one, so a script never hangs on a question.
- `export` prints to stdout so it can be piped; `-o <file>` writes a file readable by its owner only (on macOS and
  Linux, since it holds secrets in plain text), and asks before overwriting (or needs `--yes`). `export env` writes
  `KEY="value"` lines (`a:b` becomes `a__b`).
- `export azure` applies the same rules as the UI. Names that are skipped or flagged are listed on stderr; it asks
  whether to continue in a terminal, and needs `--yes` when there is none.
- `import env` reads a `.env` file (or stdin with `-`); existing keys are overwritten, and nothing is saved if any line
  cannot be applied.

**If you hand this to an AI agent**, one thing to know: `dsm get` and `dsm list --values` print real secrets, and
whatever an agent prints ends up in its context and logs. `dsm list` (keys only) and `dsm set <key> -` (value from
stdin) are the safe pair: the agent can see what exists and set what's needed without ever reading a value. There is no
MCP server or ready-made agent skill yet; it's on the [to-do list](TODO.md).

Secrets are read and written where `dotnet user-secrets` keeps them: `~/.microsoft/usersecrets/<id>/secrets.json` on
macOS and Linux, `%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json` on Windows.

## 🎨 Themes and settings

By default dsm uses **your terminal's own colours**, so whatever theme your terminal wears, dsm wears too. Press `S` to
pick a built-in theme from a list, or start with `dsm --theme dracula`.

| Theme | What it is |
|---|---|
| `terminal` | **The default.** Your terminal's own 16 colours. |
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

No theme is picked for you from your terminal's background; `terminal` is the only one that follows the terminal. All
the others are true-colour palettes with the theme's official colours, so they need a terminal with true-colour support.

Your choice (and a few other things) live in an optional `settings.json`: `~/.config/dsm/settings.json` (or
`$XDG_CONFIG_HOME/dsm/settings.json`) on macOS and Linux, `%APPDATA%\dsm\settings.json` on Windows. Comments and
trailing commas are fine. With no file you get the defaults, and a mistake in it never stops dsm: the problem shows on
the status line and that part falls back to its default.

```jsonc
{
  "theme": "terminal",          // a built-in theme, or one defined below; --theme overrides it
  "background": "terminal",     // "terminal": plain areas use your terminal's background (a tint, glass or transparency
                                //   shows through). "theme": paint the theme's own background instead (no effect on the
                                //   terminal and classic themes)
  "themes": {                   // your own themes (optional)
    "mine": {
      "extends": "mocha",       // start from any palette theme in the list above...
      "colors": { "accent": "#89b4fa", "selection": "#cba6f7" }   // ...and change only what you want
    }
  }
}
```

The `S` screen saves your choice into this file (its comments are kept; a file that isn't valid JSON is never
overwritten) and it applies the next time dsm starts. The `background` setting is edited in the file only.

A theme has nine colours, each `#rrggbb`: `background`, `text`, `subtle`, `muted`, `field`, `accent`, `selection`,
`hotkey` and `error`. Without `extends`, give all nine.

## 📦 Install

**The quick way.** One command picks the right build for your system, checks its checksum and installs it into
`~/.local/bin` (no admin rights; on Windows `%USERPROFILE%\.local\bin`). It never edits your shell or PATH: if the folder
isn't on your `PATH` it prints the line to add. Read a script before you run it: they are in [`scripts/`](scripts).

| System | Install | Uninstall |
|---|---|---|
| **Linux and macOS** (bash, zsh, sh) | `curl -fsSL https://raw.githubusercontent.com/andre-mateus/dotnet-secrets-manager/main/scripts/install.sh \| sh` | `curl -fsSL https://raw.githubusercontent.com/andre-mateus/dotnet-secrets-manager/main/scripts/uninstall.sh \| sh` |
| **Windows** (PowerShell) | `irm https://raw.githubusercontent.com/andre-mateus/dotnet-secrets-manager/main/scripts/install.ps1 \| iex` | `irm https://raw.githubusercontent.com/andre-mateus/dotnet-secrets-manager/main/scripts/uninstall.ps1 \| iex` |

Options: a version other than the latest (`sh -s -- --version 0.3.0`, or `$env:DSM_VERSION = '0.3.0'` before the Windows
command) and another folder (`--dir`, or `$env:DSM_INSTALL_DIR`). Uninstall keeps your `settings.json` unless you add
`--purge` (on Windows, save the script and run it with `-Purge`), and never touches your secrets.
The scripts need a release that has your platform's archive (from the next release on; v0.1.0 and v0.2.0 only have
Windows x64, Linux x64 and macOS Apple silicon).

**By hand.** Download the archive for your system from the [Releases](../../releases) page and extract it. It holds two files,
`dsm` (`dsm.exe` on Windows) and a small native library (`libonigwrap`) that must stay in the same folder, so put that
**folder** on your `PATH` rather than copying `dsm` alone. Each release has a `SHA256SUMS` file to check your download.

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

These are the platforms .NET 11 supports. The glibc Linux builds are made on Ubuntu 24.04, so they need glibc 2.39 or
newer (Ubuntu 24.04 and 26.04, Debian 13, RHEL 10, Fedora). Ubuntu 22.04, RHEL 8 and RHEL 9 are not supported. Not sure
which one you have? `uname -m` tells you the CPU, and on Linux `ldd --version` says so if you're on musl. 32-bit builds
are not published.

**The binaries are not code-signed** (no Windows Authenticode certificate, no Apple Developer ID). Expect a Windows
SmartScreen warning ("More info", then "Run anyway") and the macOS quarantine block below. So check what you downloaded:
compare its SHA-256 with the release's `SHA256SUMS` (`sha256sum -c SHA256SUMS --ignore-missing`, or `shasum -a 256 -c` on
macOS, or `Get-FileHash` on Windows), or build it yourself from the source (see below). A checksum from the same release
page only catches a damaged download, not a tampered release.

**🍎 macOS:** a binary downloaded with a browser is quarantined, and macOS refuses to run it ("dsm cannot be opened
because the developer cannot be verified", or "killed"). After extracting, remove the quarantine flag from the whole
folder, so the native library is cleared too:

```
xattr -dr com.apple.quarantine <folder you extracted to>
```

You need this once per download. Downloading with `curl` or `gh release download` doesn't set the flag.

## 🧪 How much to trust it

> **Made with AI-assisted tools.** This tool was written with the help of an AI coding assistant (Claude Code, by
> Anthropic), under its author's direction. It is an early, personal project that edits files holding secrets: read what
> it does before trusting it with real ones, and keep a copy of anything you can't recreate.

How much each platform has been checked:

| Platform | Built and unit tested in CI | Run by hand |
|---|---|---|
| Windows x64 | yes | yes |
| Windows Arm64 | yes | yes |
| macOS Arm64 (Apple silicon) | yes | yes |
| macOS Intel, Linux x64/Arm64 (glibc), Alpine x64/Arm64 | yes | **not yet** |

Every push and pull request builds the native binary and runs the whole test suite on each of the eight platforms, so a
binary only exists if the tests passed on that platform. "Run by hand" means the interface was used on a real machine;
the unit tests cover the logic (files, formats, commands, themes) but not the terminal interface.

## 🛠️ Build it yourself

You need the .NET 11 SDK.

```
dotnet test Dsm.slnx
dotnet run --project src/Dsm -- <folder>
dotnet publish src/Dsm -c Release     # native AOT
```

How the code is laid out: `src/Dsm.Core` is the logic (secrets files, projects, export formats) with no UI or CLI
dependency, `src/Dsm.Cli` holds the script commands (built on `System.CommandLine`), `src/Dsm.Themes` holds the colour
themes (palettes as plain data, plus the code that turns them into Terminal.Gui colours), and `src/Dsm` is the terminal
UI (Terminal.Gui) and the entry point that ties them together.

Native AOT needs a C/C++ toolchain for the OS you build on (clang and zlib on Linux, the Xcode command line tools on
macOS, the Visual Studio C++ build tools on Windows), and can't be cross-compiled between operating systems or CPU types.

## 🚢 Releases

Pushing a tag such as `v0.3.0` runs the `release` workflow: it tests and builds all eight binaries, then publishes a
GitHub Release with the archives and checksums. A tag with a dash (`v0.3.0-rc1`) becomes a pre-release. Running the
workflow by hand from the Actions tab builds the archives as downloadable artifacts without creating a release.

The `build` workflow runs the tests and an AOT publish for every platform on every push and pull request.

## 📜 License

[MIT](LICENSE). Security problems: see [SECURITY.md](SECURITY.md).
