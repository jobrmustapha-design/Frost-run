#!/usr/bin/env bash
# FROST RUN 4.0.1 — perf/stabilité via harness existant (aucun code
# jeu touché) : -perfprobe (course réelle, draw calls estimés,
# palier qualité adaptative) puis -qa31 (checks PASS/FAIL du vrai
# jeu). HOME isolé, logs conservés dans le dossier de sortie.
#
# Honnêteté : sous Xvfb/rendu logiciel les chiffres de fluidité ne
# valent PAS le Redmi. Ce script prouve stabilité (fin propre,
# 0 exception, checks) et donne des ordres de grandeur draw calls ;
# FPS réel = appareil uniquement.
#
# Usage : tools/qa-4.0.1/run_perf_stability.sh [player] [sortie]
#   QA401_TIMEOUT=900 (par phase) QA401_SKIP_QA31=1 pour perf seul.
# Sortie : 0 = OK, 1 = échec (timeout/exception/FAIL qa31), 2 = prérequis.
set -u

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
PLAYER="${1:-$ROOT/build/LinuxPlaytest/FrostRun}"
OUT="${2:-/tmp/qa401-perf-stability}"
TIMEOUT="${QA401_TIMEOUT:-900}"
W=720; H=1280

[ -x "$PLAYER" ] || { echo "ERREUR : player introuvable/exécutable : $PLAYER" >&2; exit 2; }
command -v timeout >/dev/null || { echo "ERREUR : timeout requis" >&2; exit 2; }
mkdir -p "$OUT"
FAIL=0

run_phase() {
  name="$1"; shift
  home="$(mktemp -d /tmp/qa401-home-XXXXXX)"
  log="$OUT/$name.log"
  echo "-- $name (timeout ${TIMEOUT}s, log $log)"
  if [ -z "${DISPLAY:-}" ]; then
    command -v xvfb-run >/dev/null || { echo "ERREUR : xvfb-run absent" >&2; exit 2; }
    HOME="$home" timeout "$TIMEOUT" xvfb-run -a -s "-screen 0 ${W}x${H}x24" \
      "$PLAYER" -screen-width "$W" -screen-height "$H" -screen-fullscreen 0 \
      "$@" -logFile "$log"
  else
    HOME="$home" timeout "$TIMEOUT" \
      "$PLAYER" -screen-width "$W" -screen-height "$H" -screen-fullscreen 0 \
      "$@" -logFile "$log"
  fi
  status=$?
  rm -rf "$home"
  if [ "$status" -ne 0 ]; then
    echo "   ÉCHEC $name : code $status (124 = timeout, voir $log)" >&2; FAIL=1
  fi
  if grep -q "Exception" "$log" 2>/dev/null; then
    echo "   ÉCHEC $name : exceptions dans $log" >&2
    grep -m 3 "Exception" "$log" | sed 's/^/   /' >&2; FAIL=1
  fi
}

run_phase perfprobe -perfprobe qa401
grep -E "\[PerfProbe\] (course|qualite|RESUME)" "$OUT/perfprobe.log" 2>/dev/null | sed 's/^/   /'
grep -q "\[PerfProbe\] RESUME" "$OUT/perfprobe.log" 2>/dev/null \
  || { echo "   ÉCHEC perfprobe : pas de RESUME (course non terminée)" >&2; FAIL=1; }

if [ "${QA401_SKIP_QA31:-0}" != "1" ]; then
  run_phase qa31 -qa31 -qa-out "$OUT/qa31"
  grep -E "\[Qa31\] Terminé" "$OUT/qa31.log" 2>/dev/null | sed 's/^/   /'
  grep "\[Qa31Check\].*FAIL" "$OUT/qa31.log" 2>/dev/null | sed 's/^/   /'
  grep -q "\[Qa31\] Terminé" "$OUT/qa31.log" 2>/dev/null \
    || { echo "   ÉCHEC qa31 : pas de ligne Terminé" >&2; FAIL=1; }
  if grep -q "\[Qa31Check\].*FAIL" "$OUT/qa31.log" 2>/dev/null; then
    echo "   ÉCHEC qa31 : checks FAIL ci-dessus (à trier, pas à masquer)" >&2; FAIL=1
  fi
fi

[ "$FAIL" -eq 0 ] && echo "Perf/stabilité harness OK (fluidité réelle : Redmi uniquement)."
exit "$FAIL"
