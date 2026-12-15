# Captures layout 4.0.1 — à générer avec le player 4.0.1

Ne pas copier ni écraser `../captures-4.0.0/` (baseline intacte,
vérifiée par `tools/qa-4.0.1/test_qa401.py`).

```bash
tools/qa-4.0.1/run_captures_4.0.1.sh [player-4.0.1]
python3 tools/qa-4.0.1/verify_captures.py docs/playtest/captures-4.0.1
```

Attendu : `<format>/accueil.png`, `hud-course.png`, `game-over.png`
(+ autres écrans du harness) pour 540×960, 720×1280, 720×1600,
1080×1920, 1080×2400. Puis inspection visuelle anti-débordement des
15 écrans ciblés (voir `tools/qa-4.0.1/README.md`, limites).
