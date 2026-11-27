# Demo project and screenshots

The images in `docs/images` are the real `dsm` running on a made-up solution, so they show what the app looks like
without any real secret in them.

| File | What it does |
|---|---|
| `fixture.sh <folder>` | Creates the fake "Contoso Orders" solution and its fake user-secrets. Every value is an obvious placeholder (`demo-...-not-real`) on a `.test` domain. |
| `serve.sh <folder with dsm> [port]` | Serves a throwaway terminal in a browser at `http://127.0.0.1:7681` (this machine only), running `dsm` on the fake project. **Reloading the page starts a fresh fake project.** Ctrl+C stops it and deletes everything. |
| `make-gif.sh <frames> <out.gif>` | Turns a folder of timed PNG frames (`001_700.png` = shown for 0.7 s) into a GIF with `ffmpeg`. |

## Regenerating the images

1. Build the app (`dotnet publish src/Dsm -c Release`) and run `sh docs/demo/serve.sh <folder with the dsm binary>`.
2. Drive the page with any browser automation tool (a screenshot of the `.xterm-screen` element is exactly the terminal
   grid) and save PNG frames; pause with `Sleep` between keys so the GIF is readable.
3. `sh docs/demo/make-gif.sh <frames> docs/images/<name>.gif`.

## What keeps it safe to run

- It listens on `127.0.0.1` only, for one browser at a time.
- The shell starts with an empty environment (`env -i`): none of your variables or tokens are visible to it, and its PATH
  holds only `dsm`, `bash`, `clear`, `ls` and `cat`.
- `HOME` and `XDG_CONFIG_HOME` point into a temporary folder, so your real `~/.microsoft/usersecrets` and
  `~/.config/dsm` are never read or written.
- `DSM_NO_CLIPBOARD=1` stops `dsm` from touching your clipboard.
- The shell is writable, so anyone who can reach the port can type commands as you. Run it only on a machine you trust.

Windows note: `serve.sh` is a POSIX shell script, so it runs on macOS and Linux; the screenshots in the README were made on macOS.
