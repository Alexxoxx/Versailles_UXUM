#!/usr/bin/env bash
# S4 — Arthur : publie Build/WebGL sur la branche gh-pages (GitHub Pages) sans versionner Build/ sur main.
#   1) Unity : Versailles UXUM › S4 Build › 1. Build WebGL (Build/WebGL)
#   2) depuis la racine du dépôt :  bash Tools/publier_gh_pages.sh
#   3) GitHub : Settings › Pages › Source « Deploy from a branch », branche gh-pages, dossier / (root)
#   → https://alexxoxx.github.io/Versailles_UXUM/
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
BUILD="$ROOT/Build/WebGL"
[ -f "$BUILD/index.html" ] || { echo "Aucun build : lancez d'abord Versailles UXUM › S4 Build › 1. Build WebGL" >&2; exit 1; }
TMP="$(mktemp -d)"
cd "$ROOT"
git fetch origin gh-pages 2>/dev/null || true
if git show-ref --quiet refs/remotes/origin/gh-pages; then
  git worktree add -B gh-pages "$TMP" origin/gh-pages
else
  git worktree add --detach "$TMP"
  (cd "$TMP" && git checkout --orphan gh-pages && git rm -rfq .)
fi
cleanup() { git -C "$ROOT" worktree remove --force "$TMP" 2>/dev/null || true; }
trap cleanup EXIT
(
  cd "$TMP"
  find . -mindepth 1 -maxdepth 1 ! -name .git -exec rm -rf {} +
  cp -R "$BUILD"/. .
  touch .nojekyll
  git add -A
  if git diff --cached --quiet; then echo "Build identique à la version publiée : rien à pousser."; exit 0; fi
  git commit -qm "Publication WebGL $(date +%Y-%m-%d)"
  git push origin gh-pages
)
echo "Publié. Activez Settings › Pages › Branch : gh-pages / (root) si ce n'est pas déjà fait."
echo "Puis testez https://alexxoxx.github.io/Versailles_UXUM/ dans Chrome et Safari."
