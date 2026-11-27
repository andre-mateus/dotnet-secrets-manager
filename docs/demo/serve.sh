#!/bin/sh
# Serves a throwaway terminal in your browser, running only against the fake "Contoso Orders" project, so dsm can be
# screenshotted (by you, or by a browser-automation tool pointed at the URL).
#
#   sh docs/demo/serve.sh <folder that contains the dsm binary> [port]
#
# What keeps it safe:
#  - it listens on 127.0.0.1 only, for one browser at a time;
#  - the shell starts with an EMPTY environment (env -i): none of your variables, tokens or PATH leak in, and its PATH holds
#    only dsm, bash, clear, ls and cat, and DSM_NO_CLIPBOARD=1 stops dsm from touching your real clipboard (its Azure
#    export and "c Copy" would otherwise replace it; a trimmed PATH alone does not help, dsm uses the system API);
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
demo=$(mktemp -d "${TMPDIR:-/tmp}/dsm-demo.XXXXXX")
trap 'rm -rf "$demo"' EXIT INT TERM

# The demo shell gets a PATH with only what it needs (no other tools, no pbcopy/xclip fallbacks).
mkdir "$demo/path"
ln -s "$bin/dsm" "$demo/path/dsm"
for tool in bash clear ls cat; do
  src=$(command -v "$tool") || { echo "missing $tool" >&2; exit 2; }
  ln -s "$src" "$demo/path/$tool"
done

# ttyd starts this once per browser connection, so every reload of the page gets a brand new fake project: whatever was
# edited, deleted or exported in the previous session is gone. Each session's folder is removed when you stop the script.
cat > "$demo/session.sh" <<EOF
#!/bin/sh
set -eu
s=\$(mktemp -d "$demo/s.XXXXXX")
sh "$here/fixture.sh" "\$s/fixture" >/dev/null
mkdir -p "\$s/fixture/home/.config/dsm"
# The theme paints its own background, so screenshots look the same whatever the browser terminal's colours are.
printf '{ "background": "theme" }\n' > "\$s/fixture/home/.config/dsm/settings.json"
cd "\$s/fixture/work"
exec env -i "HOME=\$s/fixture/home" "XDG_CONFIG_HOME=\$s/fixture/home/.config" \\
  "PATH=$demo/path" TERM=xterm-256color COLORTERM=truecolor LANG=en_US.UTF-8 'PS1=\$ ' \\
  BASH_SILENCE_DEPRECATION_WARNING=1 DSM_NO_CLIPBOARD=1 bash --noprofile --norc
EOF

echo "Open http://127.0.0.1:$port  (reload the page for a fresh fake project; Ctrl+C here to stop and delete everything)"
# windowOptions: Terminal.Gui asks the terminal for its size with CSI 18 t and draws nothing until it gets the answer;
# the browser terminal (xterm.js) only answers when this is switched on. The background matches Catppuccin Mocha.
ttyd -p "$port" -i 127.0.0.1 -W -m 1 -t fontSize=16 \
  -t 'windowOptions={"getWinSizeChars":true,"getWinSizePixels":true}' \
  -t 'theme={"background":"#1e1e2e","foreground":"#cdd6f4","cursor":"#f5e0dc"}' \
  sh "$demo/session.sh"
