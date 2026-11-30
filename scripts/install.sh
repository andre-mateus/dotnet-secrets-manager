#!/bin/sh
# Installs dsm (Linux and macOS) into ~/.local/bin, no admin rights needed.
#   curl -fsSL https://raw.githubusercontent.com/andre-mateus/dotnet-secrets-manager/main/scripts/install.sh | sh
# Options (after `sh -s --` when piped): --version 0.3.0   --dir <folder>   --from <archive.tar.gz>   --help
# Environment: DSM_VERSION, DSM_INSTALL_DIR.
# It never edits your shell files: if the folder is not on your PATH it prints what to add.

set -eu

REPO="andre-mateus/dotnet-secrets-manager"

say() { printf '%s\n' "$*"; }
die() { printf 'dsm install: %s\n' "$*" >&2; exit 1; }

# Prints the release name for a system, or nothing when no build exists. $3 is "musl" or "glibc" (Linux only).
rid_for() {
  case "$1/$2" in
    Linux/x86_64 | Linux/amd64)   if [ "$3" = musl ]; then echo linux-musl-x64; else echo linux-x64; fi ;;
    Linux/aarch64 | Linux/arm64)  if [ "$3" = musl ]; then echo linux-musl-arm64; else echo linux-arm64; fi ;;
    Darwin/arm64)                 echo osx-arm64 ;;
    Darwin/x86_64)                echo osx-x64 ;;
  esac
}

# Succeeds when "glibc 2.39"-style text is at least 2.39.
glibc_ok() {
  v=${1#glibc }
  major=${v%%.*}; rest=${v#*.}; minor=${rest%%.*}
  if [ "$major" -gt 2 ] 2>/dev/null; then return 0; fi
  if [ "$major" -eq 2 ] 2>/dev/null && [ "$minor" -ge 39 ] 2>/dev/null; then return 0; fi
  return 1
}

fetch() { # fetch <url> <file>   (file "-" = stdout)
  if command -v curl >/dev/null 2>&1; then curl -fsSL -o "$2" "$1"
  elif command -v wget >/dev/null 2>&1; then wget -qO "$2" "$1"
  else die "need curl or wget"; fi
}

sha256_of() {
  if command -v sha256sum >/dev/null 2>&1; then sha256sum "$1" | cut -d' ' -f1
  else shasum -a 256 "$1" | cut -d' ' -f1; fi
}

# Is the folder an exact entry of $PATH (a trailing slash does not matter)?
on_path() {
  d=${1%/}
  case ":$PATH:" in *":$d:"* | *":$d/:"*) return 0 ;; esac
  return 1
}

# Prints the PATH advice for the folder, based on the login shell. Runs nothing.
# The '~' and '$HOME' in quotes below are text shown to the user, not paths to expand.
# shellcheck disable=SC2016,SC2088
path_advice() {
  dir=$1
  shown=$dir
  [ "$dir" = "$HOME/.local/bin" ] && shown='$HOME/.local/bin'
  say ""
  say "$dir is not on your PATH, so typing 'dsm' won't find it yet."
  case "$(basename "${SHELL:-}")" in
    zsh)  file='~/.zshrc';       line="export PATH=\"$shown:\$PATH\"" ;;
    bash) file='~/.bashrc'; [ "$(uname -s)" = Darwin ] && file='~/.bash_profile' # macOS Terminal opens login shells
          line="export PATH=\"$shown:\$PATH\"" ;;
    fish) file='~/.config/fish/config.fish'; line="fish_add_path $shown" ;;
    ksh | sh | dash) file='~/.profile'; line="export PATH=\"$shown:\$PATH\"" ;;
    *)    say "Make sure $dir is added to your PATH."; return 0 ;;
  esac
  say "To add it for new terminals, run this (it appends one line to $file):"
  say ""
  say "  echo '$line' >> $file"
  say ""
  say "Then open a new terminal."
}

usage() {
  say "Installs dsm into ~/.local/bin (no admin rights). Options:"
  say "  --version 0.3.0       install that version instead of the latest (or set DSM_VERSION)"
  say "  --dir <folder>        install somewhere else (or set DSM_INSTALL_DIR)"
  say "  --from <archive>      install from a local .tar.gz instead of downloading"
  say "When piped from curl, pass options as: sh -s -- --version 0.3.0"
}

main() {
  version=${DSM_VERSION:-}
  dir=${DSM_INSTALL_DIR:-$HOME/.local/bin}
  from=
  while [ $# -gt 0 ]; do
    case "$1" in
      --version) [ $# -ge 2 ] || die "--version needs a value"; version=${2#v}; shift 2 ;;
      --dir)     [ $# -ge 2 ] || die "--dir needs a folder";    dir=$2; shift 2 ;;
      --from)    [ $# -ge 2 ] || die "--from needs an archive"; from=$2; shift 2 ;;
      -h | --help) usage; exit 0 ;;
      *) die "unknown option: $1 (try --help)" ;;
    esac
  done

  os=$(uname -s); arch=$(uname -m); libc=glibc
  if [ "$os" = Darwin ] && [ "$(sysctl -n hw.optional.arm64 2>/dev/null || true)" = 1 ]; then arch=arm64; fi # Rosetta shell on an Arm Mac
  if [ "$os" = Linux ]; then
    if [ -e /etc/alpine-release ] || { ldd --version 2>&1 || true; } | grep -qi musl; then libc=musl; fi
  fi
  rid=$(rid_for "$os" "$arch" "$libc")
  [ -n "$rid" ] || die "no dsm build for $os $arch. Builds exist for Linux and macOS on x64 and Arm64, and for Alpine (musl)."
  if [ "$os" = Linux ] && [ "$libc" = glibc ]; then
    g=$(getconf GNU_LIBC_VERSION 2>/dev/null || echo "glibc 0.0")
    glibc_ok "$g" || die "this build needs glibc 2.39 or newer (Ubuntu 24.04+, Debian 13, RHEL 10, Fedora); this system has ${g#glibc }."
  fi

  work=$(mktemp -d "${TMPDIR:-/tmp}/dsm-install.XXXXXX")
  trap 'rm -rf "$work"' EXIT INT TERM

  if [ -n "$from" ]; then
    [ -f "$from" ] || die "archive not found: $from"
    archive=$from
  else
    if [ -z "$version" ]; then
      say "Looking up the latest release..."
      fetch "https://api.github.com/repos/$REPO/releases/latest" - >"$work/latest.json" || die "could not look up the latest release"
      version=$(sed -n 's/.*"tag_name": *"v\{0,1\}\([^"]*\)".*/\1/p' "$work/latest.json" | head -n 1)
      [ -n "$version" ] || die "could not read the latest version"
    fi
    name="dsm-$version-$rid.tar.gz"
    base="https://github.com/$REPO/releases/download/v$version"
    say "Downloading $name ..."
    fetch "$base/$name" "$work/$name" || die "no $rid build in version $version (older releases only have linux-x64, osx-arm64 and win-x64)"
    fetch "$base/SHA256SUMS" "$work/SHA256SUMS" || die "could not download SHA256SUMS"
    want=$(grep " $name\$" "$work/SHA256SUMS" | cut -d' ' -f1)
    [ -n "$want" ] || die "$name is not in SHA256SUMS"
    [ "$(sha256_of "$work/$name")" = "$want" ] || die "checksum mismatch for $name; nothing was installed"
    say "Checksum OK."
    archive=$work/$name
  fi

  mkdir -p "$work/x" "$dir"
  tar -xzf "$archive" -C "$work/x"
  [ -f "$work/x/dsm" ] || die "the archive has no 'dsm' file"
  # Copy under a temporary name and rename, so replacing a running dsm works.
  for f in "$work"/x/dsm "$work"/x/libonigwrap.*; do
    [ -f "$f" ] || continue
    b=$(basename "$f")
    cp "$f" "$dir/.$b.new" && chmod 755 "$dir/.$b.new" && mv -f "$dir/.$b.new" "$dir/$b"
  done
  say "Installed to $dir"

  # macOS marks files downloaded by a browser as quarantined; the script only reports it.
  flagged=
  if [ "$os" = Darwin ]; then
    for f in "$dir"/dsm "$dir"/libonigwrap.*; do
      [ -f "$f" ] && xattr -p com.apple.quarantine "$f" >/dev/null 2>&1 && flagged="$flagged \"$f\""
    done
  fi

  if [ -n "$flagged" ]; then
    say "Not run yet: macOS has quarantined the files (see the end)."
  elif ver=$("$dir/dsm" --version 2>&1); then
    say "dsm $ver is ready."
  else
    say "Installed, but 'dsm --version' failed:"; say "$ver"
  fi

  on_path "$dir" || path_advice "$dir"

  if [ -n "$flagged" ]; then
    say ""
    say "macOS refuses to run files that were downloaded by a browser. To allow dsm, run:"
    say ""
    say "  xattr -d com.apple.quarantine$flagged"
    say ""
    say "Then check it with: dsm --version"
  fi
}

main "$@"
