# dsm: TUI manager for .NET user-secrets (design, approved)

## Intent
A `dotnet tool` (`dsm`) to view and edit user-secrets across a solution, replacing an untrusted third-party tool. Reads/writes `~/.microsoft/usersecrets/<UserSecretsId>/secrets.json` directly.

## Goals
- Scan cwd for a `.sln`/`.slnx` (fallback: csproj files); list each project's secrets.
- Edit one secret at a time, or the raw `secrets.json` (validated before save).
- Project without `UserSecretsId`: ASK the user first, then generate a GUID and write it into the csproj.
- Masking of values is an option (toggle, `r`), not a rule.
- Native AOT compatible if possible (no reflection JSON, XDocument for csproj, JsonNode/source-gen for JSON).
- Extras: `.env` import/export, copy key.

## Non-goals
Encryption, sync, diff view, calling `dotnet user-secrets`.

## Approaches
Terminal.Gui v2 (chosen: real widgets; pre-release, AOT compat must be verified) vs Spectre.Console (print-only, no real editing). Direct file IO chosen over shelling out to the CLI.

## Design
- .NET 11, `PackAsTool`, command `dsm`, `PublishAot` verified; if Terminal.Gui blocks AOT, fall back to a framework-dependent tool and say so.
- Layout: left tree (solution > projects, secret count), right key/value table.
- Keys: `a` add, `e` edit, `d` delete, `r` toggle mask, `J` raw JSON, `/` filter, `q` quit.
- Nested keys shown flat (`A:B`).
- Tests for the store (read/write/init/csproj edit).

## Left to builder
Exact widget wiring, `.env` format details.
