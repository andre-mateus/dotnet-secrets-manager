# Security policy

dsm reads and writes the files that hold a developer's .NET user-secrets, so a security problem here can expose real
credentials. Reports are welcome.

## Reporting a vulnerability

Please **don't open a public issue** for a security problem. Use GitHub's private reporting instead: on the repository's
**Security** tab, choose **Report a vulnerability**. Include what you did, what you expected and what happened, the dsm
version (`dsm --version`) and your operating system. Never include real secret values; use made-up ones.

This is a personal project, so there is no guaranteed response time, but a report is read and answered as soon as
possible and credited in the fix unless you prefer otherwise.

## Supported versions

Only the latest release gets fixes.

## What dsm does and does not protect

- It is a local tool. It makes no network calls and sends nothing anywhere.
- Secrets stay in the standard user-secrets file. Files dsm creates with secret values (the export commands) are
  readable by the owner only on macOS and Linux. An existing file that is overwritten keeps its old permissions. On
  Windows they get the default permissions of the folder.
- Copy and the Azure export put values on the clipboard. Set `DSM_NO_CLIPBOARD=1` to turn that off.
- `dsm get` and `dsm list --values` print secret values to the terminal and to any pipe or log capturing it.
- The release binaries are **not code-signed**. Verify a download against the `SHA256SUMS` file of its release, or build
  from source (see the README).
- user-secrets are plain text on disk. They are a development convenience, not a vault.
