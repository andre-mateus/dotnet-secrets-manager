# TODO

Planned work and ideas. Tick items off as they ship. **[?]** means a decision is needed first.

## 1. Config file and more themes

- [x] Themes are data in their own library (`Dsm.Themes`): a palette is nine named colours (accent, selection, hotkey,
  error, ...), so a new theme is a few lines. No change in how anything looks.
- [x] Settings file `settings.json`: `$XDG_CONFIG_HOME/dsm/settings.json`, else `~/.config/dsm/settings.json` on macOS and
  Linux, `%APPDATA%\dsm\settings.json` on Windows (**[?]** the Windows location was my pick; say if you want
  `~/.config/dsm` there too). Comments allowed. A broken file or value never stops dsm: it becomes a warning on the status
  line and that part falls back to its default. Precedence: `--theme` flag, then the file, then the default.
- [x] The default theme is `terminal`: the terminal's own palette, so the terminal's theme restyles the app.
- [x] `"background"` setting: `"terminal"` (default: plain areas follow the terminal's background, so tint, glass and
  transparency show through) or `"theme"` (paint the theme's own background). File only, not in the UI.
- [x] Custom themes in the file: `"themes": { "mine": { "extends": "mocha", "colors": { "accent": "#89b4fa" } } }`.
- [x] Settings screen in the terminal UI (`S`), for now only the theme. Saves to settings.json and keeps its comments.
  The background setting stays file-only. It saves and asks for a restart.
- [ ] **[?]** Apply the chosen theme live, without a restart. Needs a try in a real terminal first: the colours of
  a running UI have to be swapped and everything redrawn, and switching to or from the terminal theme changes the colour
  mode of the driver.
- [x] More built-in themes as standalone themes, each from its official palette (17 palette themes now): Dracula,
  Tokyo Night (night, storm, day), Solarized (dark, light), Gruvbox (dark, light), Nord, One Dark, Rose Pine (main,
  moon, dawn), next to the four Catppuccin flavours. A contrast test guards the readability of every one.
- [x] No automatic theme: the `catppuccin` name (which picked Mocha or Latte by asking the terminal for its background,
  up to 0.3 s at every start) was removed. Use `mocha`, `macchiato`, `frappe` or `latte`. `terminal` is the only theme
  that follows the terminal. A `"theme": "catppuccin"` in an old settings.json now shows a warning and falls back.
- [ ] More themes later, if wanted: Monokai, Material, Ayu, Everforest, Kanagawa, GitHub light/dark. Nord and One Dark
  have no official light variant, so none was added.
- [ ] Other settings that would fit later: start masked or not, default Azure target, default slot-setting answer.

## 1b. Raw JSON editor: highlighting and validation

- [x] **Syntax highlighting** in the raw editor, the typed-value preview and the Azure JSON, in the active theme's colours
  (names: accent, numbers: selection, true/false/null: hotkey, comments and punctuation: subtle). A colour under 2.5:1 on
  the editor background is dropped to plain text. Built on `TextView`'s per-cell colour hook and a forgiving scanner
  (`JsonLexer`); select, cut, undo and typing were checked in the real UI.
- [ ] Highlighting: not yet tried on a very large file (colouring stops above 200,000 characters and rescans the whole text
  after each edit; rescan only the changed lines if it ever feels slow), and the `terminal` theme's ANSI colours are
  a convention, not checked against many terminal palettes.
- [ ] Mark the invalid spot in the editor with the theme's error colour. The colouring scanner does not validate, so this
  needs the parser's error position first (see "Pinpoint the error").
- [x] **A validator so the file can't be broken by hand.** Saving invalid JSON is refused ("Invalid JSON - nothing
  saved"). Seen working in the real UI.
- [ ] **Pinpoint the error.** Today the message is the raw .NET text with zero-based positions ("'o' is an invalid start
  of a value. LineNumber: 0 | BytePositionInLine: 0"), and after you dismiss it the editor closes and the typed text is
  lost. Wanted: "line 1, column 1" plus a plain reason, the editor reopened with the text and the cursor on the error
  (the value editor already reopens after a bad value). Nice extra: mark the line, jump to the next error.

## 1c. UI polish found while driving the real TUI

- [ ] No sign that a filter is active after `/` (the list just shrinks): show it in the pane title, e.g. `Secrets · Worker · filter: smtp`.
- [ ] The hint bar is cut off in a narrow terminal (`A Azure`, `S Settings`, `q Quit` disappear below about 100 columns):
  wrap it onto two lines or show a short form.
- [ ] The theme list has 19 rows and scrolls after 12, with no sign that there are more: add a "(19 themes)" or a scroll mark.
- [ ] **Agent support.** The script commands already work for AI agents (keys-only `list`, value-from-stdin `set`, exit
  codes, no prompts without a terminal). Still missing: an `AGENTS.md` or skill that says which commands are safe to use
  (never `get` / `--values`), and maybe an MCP server with a safe subset (list keys, set from stdin or an env var, export
  the Azure JSON to a file) that never returns a secret value.
- [ ] A long value is cut at the pane edge with no ellipsis; show `…`.
- [ ] `.env` import of a key that is not there yet creates text (`"true"`, `"30"`) since a `.env` file has no types;
  offer to guess the type (number, true/false) or say so in the status line.
- [ ] The Azure export and `c Copy` write to the clipboard without asking (a demo run overwrote the real clipboard with
  fake values). `DSM_NO_CLIPBOARD=1` now turns it off; still to decide: ask first, or only copy when the user presses a key.
- [ ] The Azure JSON dialog shows `^S save`, which is meaningless there (nothing is saved): use its own hint line.
- [ ] **Robustness:** `dsm` draws nothing in a terminal that ignores the window-size query (CSI 18 t), such as xterm.js
  without `windowOptions`. After a short wait it could fall back to the size the operating system reports.
- [x] Screenshots and GIFs of a real workflow for the README (the fake project and the scripts are in `docs/demo`).
  Done on macOS Arm64 only; shots of the Windows build would be nice.

## 2. appsettings.json to user-secrets migration

Main use: migrating older repos, i.e. importing the values from committed config files into user-secrets and
removing them from the repo. So **Move** is the main path and Copy the cautious one.

- [ ] The Move confirmation must say that removing a value from the file does **not** remove it from git history:
  older commits still contain it, so anything that was a real credential should be rotated.
- [ ] Optional on Move: leave an empty placeholder (key with a blank value) so the shape of the configuration stays
  documented for the next person.

- [ ] Read `appsettings.json` and the environment files (`appsettings.Development.json`, `.Staging.json`,
  `.Production.json`, ...) from the project folder.
- [ ] A screen that lists the **top-level entries** (sections and values) of the chosen file, with checkboxes:
  migrate everything, or only the ones you tick.
- [ ] Keep the common defaults out of the way: do not pre-select things like `Logging` and `AllowedHosts`.
  Pre-select entries that look like secrets (names containing password, secret, key, token, `ConnectionStrings`).
- [ ] Preview before writing: what goes into secrets, and which keys already exist there (skip or overwrite, per key).
- [ ] Two buttons, **Copy** and **Move** (decided). Copy adds the chosen entries to the secrets and leaves the
  appsettings file alone. Move also removes them from the appsettings file with the comment-preserving editor, after
  a confirmation that lists exactly what will be removed. The secrets are written and checked first, so a failed
  removal can never lose a value. A section left empty by a Move is removed, unless it still holds a comment.
- [ ] Environments. User-secrets are one file, and ASP.NET Core only loads them in the Development environment by
  default. So a Move from `appsettings.Production.json` would take values out of the real Production configuration
  and nothing would put them back. For Staging/Production files: a warning dialog that asks to continue or cancel
  (decided: warnings are asked, not just shown), and an offer to also produce the Azure export for the moved
  entries so the values are not lost.
  **[?]** Should Staging/Production entries also be written into the developer's user-secrets, or only go to the
  Azure export (or Key Vault, below)? Putting production credentials in a developer's local secrets file is
  questionable.
- [ ] Tests: nested sections, arrays, comments in `appsettings.json`, keys that already exist, empty selection.

## 3. Ideas that need your input

### Azure Key Vault
- [ ] **Key Vault references in the Azure export** (smallest step, no sign-in needed). Instead of values, the
  Advanced edit JSON would hold `@Microsoft.KeyVault(VaultName=...;SecretName=...)`, so the real secrets never
  leave the vault. Builds on the existing export.
- [ ] **Import from a vault into user-secrets** and/or **push user-secrets to a vault.** Needs a sign-in
  (`az login` through the `az` CLI, or the Azure SDK) and a name mapping: vault names allow only letters, digits and
  `-`, and the .NET provider maps `--` to `:`.
  **[?]** Which direction, which sign-in, and one fixed vault or a picker? Note the Azure SDK has had limited
  native AOT support, so calling the REST API with a token from `az` may fit better.

### Other candidates
- [x] Non-interactive commands for scripts and CI: `list`, `get`, `set`, `remove`, `init`, `path`.
- [x] More non-interactive commands: `export env`, `export azure --target linux|windows`, `import env`.
- [ ] Template export: a `secrets.template.json` with the keys and blank values, safe to commit, so a teammate can
  see which secrets are needed. Plus a "which keys are missing" check against it.
- [ ] Find orphaned secrets: list the ids in the user-secrets folder that no project uses any more, and delete
  the stale ones.
- [ ] A secret generator in the typed builder (random password, GUID, base64 key of N bytes, e.g. a JWT signing key).
- [ ] More export targets: Docker/compose env, Kubernetes Secret YAML, `gh secret set` for GitHub Actions,
  a `dotnet user-secrets set` script.
- [ ] Undo and history: keep a copy before each save so a change can be rolled back.
- [ ] Set the same secret in several projects of a solution at once.

## Release housekeeping

- [ ] **Before the repo is ever made public:** review the whole git history and the tags, not just the current files.
  Things removed from the tree can still be in old commits and in the generated "Source code" zips.

- [x] MIT `LICENSE` and a `SECURITY.md` (private vulnerability reporting must be switched on in the repo settings once it is public).
- [ ] NuGet package: id, metadata, then a manual publish job. Package id `dotnet-secrets-manager` (command stays `dsm`)
  was the proposal, undecided.
- [ ] Release provenance: an attestation step (`actions/attest-build-provenance`) so a download can be verified against the
  workflow that built it, and Dependabot for the GitHub Actions versions.
- [ ] Smoke test in CI: start `dsm` in a pseudo-terminal on Linux and macOS, send `q`, check it exits cleanly.
  Then drop `libonigwrap` from the archives if it is never needed (single file).
- [x] Builds for the platforms .NET 11 supports: Linux x64/Arm64 on `ubuntu-24.04` (glibc 2.39+; Ubuntu 22.04 is deliberately not supported), Alpine musl
  x64/Arm64 (in the .NET Alpine SDK image), Windows x64/Arm64, macOS Arm64 and Intel.
- [ ] **[?]** RHEL 9 and 8. .NET 11 supports them (RHEL 9 has glibc 2.34, RHEL 8 has 2.28; its own Linux baseline is glibc
  2.27), but the Ubuntu 24.04 build needs 2.39, so it won't run there. Only worth it if someone needs those: build the
  glibc targets in an older-glibc container.
- [ ] Not built: 32-bit Windows (x86) and Linux Arm32 (Alpine, Debian, Fedora, Ubuntu). .NET 11 supports them; whether
  Native AOT can target them, and whether anyone needs them, is unverified.
- [ ] Intel macOS (supported by .NET 11) builds on `macos-15-intel`, the last Intel runner image GitHub offers; check its
  end date and drop the `osx-x64` build when it goes.
- [ ] Code signing for the macOS and Windows binaries.
