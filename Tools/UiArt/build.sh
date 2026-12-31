#!/bin/sh
# Paints the interface sprites (art.js) with headless Chrome and writes them into a folder.
# Usage: build.sh <out folder> [plates|portraits|backdrops|all] [folder with the pictures before the grading]
# "portraits" is the part of "plates" with the heroes: their icons, frames and the shop cards. "plates" takes seconds; run "plates" and "backdrops" side by side when both are needed.
set -e
here=$(cd "$(dirname "$0")" && pwd -W 2>/dev/null || pwd); out=${1:?out folder}; what=${2:-plates}; old=${3:-}
chrome=${CHROME:-"/c/Program Files/Google/Chrome/Application/chrome.exe"}; mkdir -p "$out"; tmp=$(mktemp -d)
"$chrome" --headless=new --disable-gpu --allow-file-access-from-files --user-data-dir="$(cygpath -m "$tmp/profile")" --virtual-time-budget=600000 --dump-dom "file:///$here/index.html?what=$what&old=file:///$old" 2>/dev/null > "$tmp/dump.html"
mkdir "$tmp/b64"; awk -v RS='<i id="' -v dir="$tmp/b64" 'NR > 1 { q = index($0, "\""); n = substr($0, 1, q - 1); s = substr($0, q + 2); e = index(s, "<"); printf "%s", substr(s, 1, e - 1) > (dir "/" n); close(dir "/" n) }' "$tmp/dump.html"
if [ -f "$tmp/b64/ERROR" ]; then cat "$tmp/b64/ERROR"; exit 1; fi
ls "$tmp/b64" | xargs -P 6 -I{} sh -c 'base64 -d "$1/b64/$3" > "$2/$3.png"' _ "$tmp" "$out" {}
ls "$tmp/b64" | wc -l; rm -rf "$tmp"
