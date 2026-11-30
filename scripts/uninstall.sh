#!/bin/sh
# Removes dsm (Linux and macOS) from ~/.local/bin.
#   curl -fsSL https://raw.githubusercontent.com/andre-mateus/dotnet-secrets-manager/main/scripts/uninstall.sh | sh
# Options (after `sh -s --` when piped): --dir <folder>   --purge   --help
# It removes only dsm's own files. Your secrets are never touched, and settings.json only with --purge.

set -eu

say() { printf '%s\n' "$*"; }
die() { printf 'dsm uninstall: %s\n' "$*" >&2; exit 1; }

main() {
  dir=${DSM_INSTALL_DIR:-$HOME/.local/bin}
  purge=
  while [ $# -gt 0 ]; do
    case "$1" in
      --dir)   [ $# -ge 2 ] || die "--dir needs a folder"; dir=$2; shift 2 ;;
      --purge) purge=1; shift ;;
      -h | --help)
        say "Removes dsm from ~/.local/bin. Options: --dir <folder>, --purge (also delete settings.json)."
        say "When piped from curl, pass options as: sh -s -- --purge"
        exit 0 ;;
      *) die "unknown option: $1 (try --help)" ;;
    esac
  done

  removed=0
  for f in "$dir"/dsm "$dir"/libonigwrap.*; do
    [ -f "$f" ] || continue
    rm -f "$f"; say "Removed $f"; removed=1
  done
  [ "$removed" = 1 ] || say "No dsm files in $dir (nothing to remove)."
  # Remove the folder only if nothing else lives in it.
  if [ -d "$dir" ] && rmdir "$dir" 2>/dev/null; then say "Removed the empty folder $dir"; fi

  settings=${XDG_CONFIG_HOME:-$HOME/.config}/dsm
  if [ -d "$settings" ]; then
    if [ -n "$purge" ]; then rm -rf "$settings"; say "Removed your settings: $settings"
    else say "Kept your settings in $settings (run again with --purge to delete them)."; fi
  fi
  say "Your user-secrets files are untouched."
  say "If you added $dir to your PATH for dsm, you can remove that line from your shell file."
}

main "$@"
