#!/bin/sh
# Serves a throwaway terminal in your browser, running only against the fake "Contoso Orders" project, so dsm can be
# screenshotted (by you, or by a browser-automation tool pointed at the URL).
#
#   sh docs/demo/serve.sh <folder that contains the dsm binary> [port]
#
# What keeps it safe:
#  - it listens on 127.0.0.1 only, for one browser at a time;
#  - the shell starts with an EMPTY environment (env -i): none of your variables, tokens or PATH leak in, and its PATH holds
#    only dsm, bash, clear, ls and cat (no clipboard tools, so your real clipboard is never touched);
#  - HOME and XDG_CONFIG_HOME point into a temporary folder holding fake secrets (see fixture.sh), so your real
#    ~/.microsoft/usersecrets and ~/.config/dsm are never read or written;
#  - the temporary folder is deleted when you stop the script (Ctrl+C).
# The shell is writable, so anyone who can reach the port can type commands as you: only run it on a machine you trust.
set -eu

[ $# -ge 1 ] || { echo "usage: sh serve.sh <folder with the dsm binary> [port]" >&2; exit 2; }
bin=$(cd "$1" && pwd)
port=${2:-7681}
[ -x "$bin/dsm" ] || { echo "no dsm binary in $bin" >&2; exit 2; }
command -v ttyd >/dev/null || { echo "ttyd is not installed (brew install ttyd)" >&2; exit 2; }

here=$(cd "$(dirname "$0")" && pwd)
demo=$(mktemp -d)
trap 'rm -rf "$demo"' EXIT INT TERM
sh "$here/fixture.sh" "$demo/fixture" >/dev/null

# The demo shell gets a PATH with only what it needs, so dsm cannot reach pbcopy/xclip and overwrite your real clipboard
# (its Azure export and "c Copy" put text there).
mkdir "$demo/path"
ln -s "$bin/dsm" "$demo/path/dsm"
for tool in bash clear ls cat; do
  src=$(command -v "$tool") || { echo "missing $tool" >&2; exit 2; }
  ln -s "$src" "$demo/path/$tool"
done

echo "Open http://127.0.0.1:$port  (Ctrl+C here to stop and delete the fake project)"
# windowOptions: Terminal.Gui asks the terminal for its size with CSI 18 t and draws nothing until it gets the answer;
# the browser terminal (xterm.js) only answers when this is switched on.
ttyd -p "$port" -i 127.0.0.1 -W -m 1 -w "$demo/fixture/work" -t fontSize=16 \
  -t 'windowOptions={"getWinSizeChars":true,"getWinSizePixels":true}' \
  env -i "HOME=$demo/fixture/home" "XDG_CONFIG_HOME=$demo/fixture/home/.config" \
  "PATH=$demo/path" TERM=xterm-256color COLORTERM=truecolor LANG=en_US.UTF-8 'PS1=$ ' \
  BASH_SILENCE_DEPRECATION_WARNING=1 bash --noprofile --norc
