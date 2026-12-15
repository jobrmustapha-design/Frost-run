#!/usr/bin/env bash
# FROST RUN 4.0.1 — captures layout 5 formats via le harness existant
# ResponsiveCaptureDirector (-responsive-capture, aucun code jeu touché).
# Écrans : accueil, HUD course réelle, fin de course (+ les autres écrans
# du harness, conservés tels quels). Sortie PNG dans
# docs/playtest/captures-4.0.1/<format>/ — captures-4.0.0/ jamais touché.
#
# Usage :
#   tools/qa-4.0.1/run_captures_4.0.1.sh [player] [dossier-sortie]
#   player défaut : build/LinuxPlaytest/FrostRun (doit être le build
#   4.0.1 pour des captures 4.0.1 ; le binaire 4.0.0 ne prouve que le
#   harness). HOME isolé par format : aucun save joueur modifié.
# Sortie : 0 = captures + vérification OK, 1 = échec, 2 = prérequis.
set -u

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
PLAYER="${1:-$ROOT/build/LinuxPlaytest/FrostRun}"
OUT="${2:-$ROOT/docs/playtest/captures-4.0.1}"
FORMATS="540x960 720x1280 720x1600 1080x1920 1080x2400"
TIMEOUT="${QA401_TIMEOUT:-900}"  # observé 4.0.0 : >240 s/format sous Xvfb chargé

case "$OUT" in
  *captures-4.0.0*) echo "REFUS : ne jamais écraser captures-4.0.0 ($OUT)" >&2; exit 2 ;;
esac
[ -x "$PLAYER" ] || { echo "ERREUR : player introuvable/exécutable : $PLAYER" >&2; exit 2; }
command -v timeout >/dev/null || { echo "ERREUR : timeout requis" >&2; exit 2; }
if [ -d "$OUT" ] && [ -n "$(find "$OUT" -name '*.png' -o -name '*.jpg' | head -1)" ]; then
  echo "REFUS : $OUT contient déjà des captures (les déplacer d'abord)" >&2; exit 2
fi

RUNNER=()
if [ -z "${DISPLAY:-}" ]; then
  command -v xvfb-run >/dev/null || { echo "ERREUR : pas de DISPLAY et xvfb-run absent" >&2; exit 2; }
  RUNNER=(xvfb-run -a)
fi

echo "== Captures layout 4.0.1 : player=$PLAYER sortie=$OUT =="
FAIL=0
for fmt in $FORMATS; do
  w="${fmt%x*}"; h="${fmt#*x}"
  dir="$OUT/$fmt"
  home="$(mktemp -d /tmp/qa401-home-XXXXXX)"
  mkdir -p "$dir"
  echo "-- $fmt (timeout ${TIMEOUT}s, HOME isolé $home)"
  # -screen 0 WxHx24 : l'écran virtuel Xvfb doit couvrir la fenêtre,
  # sinon Unity peut retomber sur une autre résolution.
  if [ "${#RUNNER[@]}" -gt 0 ]; then
    HOME="$home" timeout "$TIMEOUT" xvfb-run -a -s "-screen 0 ${w}x${h}x24" \
      "$PLAYER" -screen-width "$w" -screen-height "$h" -screen-fullscreen 0 \
      -responsive-capture -rc-out "$dir" -logFile "$dir/player.log"
  else
    HOME="$home" timeout "$TIMEOUT" \
      "$PLAYER" -screen-width "$w" -screen-height "$h" -screen-fullscreen 0 \
      -responsive-capture -rc-out "$dir" -logFile "$dir/player.log"
  fi
  status=$?
  rm -rf "$home"
  if [ "$status" -ne 0 ]; then
    echo "   ÉCHEC player $fmt (code $status, voir $dir/player.log)" >&2; FAIL=1; continue
  fi
  if grep -q "Exception" "$dir/player.log" 2>/dev/null; then
    echo "   ÉCHEC exceptions dans $dir/player.log" >&2; FAIL=1
  fi
  grep -E "\[ResponsiveCapture\] (écran|terminé)" "$dir/player.log" 2>/dev/null | sed 's/^/   /'
done

python3 "$ROOT/tools/qa-4.0.1/verify_captures.py" "$OUT" || FAIL=1
[ "$FAIL" -eq 0 ] && echo "Captures OK. Reste : inspection visuelle anti-débordement (README.md)."
exit "$FAIL"
