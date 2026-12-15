#!/usr/bin/env python3
"""Tests QA automatisés FROST RUN 4.0.1 (agent 4/6, dépenses 0).

Périmètre : tools/qa-4.0.1/ uniquement. Les sources Assets/ sont lues
en lecture seule (contrat d'implémentation), jamais modifiées ici.

Spécification testée
--------------------
1. Tutoriel badges : badge d'action visible uniquement sur les
   3 obstacles d'enseignement du début de course (un par geste
   SAUTE/GLISSE/ESQUIVE, 3 premières rangées spawnées, latéraux
   exclus), puis AUCUN badge ensuite, trains inclus. Le comportement
   fin est testé en C# (NonRegression401Tests, TutorialBadgeLogic) ;
   ici le contrat de branchement TrackManager/culling/pool.
2. Reset : le compteur repart à zéro à chaque nouvelle course
   (TrackManager.ClearRun, appelé par GameManager.StartRun).
3. Layout fin de course / accueil / HUD sans débordement aux
   5 formats de référence, dans la limite du harness existant
   (-responsive-capture) : arithmétique du CanvasScaler extraite de
   la source + inventaire/dimensions/variance des captures.
   L'absence de débordement visuel reste à inspecter sur les images
   captures-4.0.1/ (un test pixel ne peut pas la prouver).

Sur le code 4.0.0 ces tests badges échouaient (badge partout) ;
ils passent depuis le branchement TutorialBadgeLogic 4.0.1.
Compléments remarques Mustapha : contrat Continuer anti double-débit
(GameManager), prix boutique UI depuis le catalogue, icônes héros,
harness perf/stabilité. Le comportement économie/missions/continuer/
boutique est testé en C# dans tools/logic-tests (447 checks).

Usage : python3 tools/qa-4.0.1/test_qa401.py [-v]
Code de sortie 0 = tout passe (skips explicites acceptés), 1 sinon.
"""
import os
import re
import sys
import unittest

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import qa401_lib as lib

TRACK_MANAGER = "Assets/_Project/Scripts/Gameplay/TrackManager.cs"
OBSTACLE_VIEW = "Assets/_Project/Scripts/Tracks/ObstacleView.cs"
UI_MANAGER = "Assets/_Project/Scripts/UI/UIManager.cs"
RESPONSIVE = "Assets/_Project/Scripts/UI/ResponsiveCaptureDirector.cs"
CAPTURES_400 = os.path.join(lib.ROOT, "docs/playtest/captures-4.0.0")
CAPTURES_401 = os.path.join(lib.ROOT, "docs/playtest/captures-4.0.1")


def badge_counter_names(cs):
    """Champs compteur plausibles du gate badges (nom badge/tutorial)."""
    names = re.findall(
        r"private\s+int\s+(_\w*(?:[Bb]adge|[Tt]utorial)\w*)\s*(?:=[^;]*)?;",
        cs)
    return names


def limit_three_evidence(cs, counters):
    """Preuve d'une limite = 3 : constante nommée badge/tutorial = 3,
    ou comparaison du compteur à 3 (< 3 / <= 2 / == 3...)."""
    if re.search(r"(?:const|static\s+readonly)\s+int\s+\w*"
                 r"(?:[Bb]adge|[Tt]utorial)\w*\s*=\s*3\s*;", cs):
        return True
    for name in counters:
        if re.search(re.escape(name) + r"\s*(?:<|<=|==|!=|>|>=)\s*"
                     r"(?:3|2)\b", cs):
            return True
        if re.search(r"(?:3|2)\s*(?:<|<=|==|!=|>|>=)\s*"
                     + re.escape(name), cs):
            return True
    return False


class TutorialBadges401(unittest.TestCase):
    """Gate badges tutoriel : 3 premiers obstacles, puis aucun."""

    @classmethod
    def setUpClass(cls):
        cls.tm = lib.strip_comments(lib.read_source(TRACK_MANAGER))
        cls.ov = lib.strip_comments(lib.read_source(OBSTACLE_VIEW))
        logic_path = ("Assets/_Project/Scripts/Gameplay/"
                      "TutorialBadgeLogic.cs")
        cls.logic = ""
        if os.path.isfile(os.path.join(lib.ROOT, logic_path)):
            cls.logic = lib.strip_comments(lib.read_source(logic_path))
        cls.spawn_obstacle = lib.method_body(cls.tm, "SpawnObstacle") or ""
        cls.spawn_beat = lib.method_body(cls.tm, "SpawnBeat") or ""
        cls.clear_run = lib.method_body(cls.tm, "ClearRun") or ""
        cls.counters = badge_counter_names(cls.tm)

    def test_compteur_par_course_et_limite_3(self):
        self.assertTrue(
            self.counters,
            "aucun champ compteur badges/tutoriel (private int _*Badge* "
            "ou _*Tutorial*) dans TrackManager : le gate « 3 premiers "
            "obstacles » n'est pas implémenté (4.0.0 : badge partout)")
        self.assertTrue(
            limit_three_evidence(self.tm + self.logic, self.counters)
            or "TutorialBeatCount = 3" in self.logic,
            "compteur %s présent mais aucune limite 3 (constante = 3 ou "
            "comparaison < 3 / <= 2)" % self.counters)
        self.assertIn("ShouldShowBadge", self.spawn_obstacle,
                      "SpawnObstacle ne consulte pas TutorialBadgeLogic."
                      "ShouldShowBadge : décision badge non centralisée")

    def test_gate_au_spawn_pas_inconditionnel(self):
        calls = re.findall(r"SetBadgeVisible\(([^;]*?)\)\s*;",
                           self.spawn_obstacle)
        self.assertTrue(calls,
                        "SpawnObstacle n'appelle pas SetBadgeVisible : "
                        "les obstacles poolés garderaient l'état badge "
                        "de leur vie précédente")
        for arg in calls:
            self.assertNotEqual(
                arg.strip(), "ShowObstacleBadges",
                "SetBadgeVisible(ShowObstacleBadges) inconditionnel "
                "(état 4.0.0) : tous les obstacles portent un badge")
        gate_zone = self.spawn_obstacle + self.spawn_beat
        gated = any(name in gate_zone for name in self.counters) or \
            re.search(r"[Tt]utorial|[Bb]adge", gate_zone) and \
            re.search(r"<\s*3|<=\s*2", gate_zone)
        self.assertTrue(
            gated,
            "ni SpawnObstacle ni SpawnBeat ne consultent le compteur "
            "badges : la visibilité n'est pas limitée aux 3 premiers")

    def test_increment_par_obstacle_pas_par_rangee(self):
        # L'incrément doit être dans le chemin par obstacle
        # (SpawnObstacle, ou boucle de SpawnBeat), pas une fois par
        # rangée : sinon les rangées tutoriel multi-obstacles
        # dépassent les 3 badges.
        incremented = []
        for name in self.counters:
            pat = re.escape(name) + r"\s*(?:\+\+|\+=\s*1\b|=\s*" \
                + re.escape(name) + r"\s*\+\s*1\b)"
            if re.search(pat, self.spawn_obstacle):
                incremented.append(name)
            elif re.search(pat, self.spawn_beat):
                loop_at = self.spawn_beat.find("for")
                inc_at = re.search(pat, self.spawn_beat).start()
                if 0 <= loop_at < inc_at:
                    incremented.append(name)
        self.assertTrue(
            incremented,
            "compteur %s jamais incrémenté par obstacle spawné "
            "(SpawnObstacle ou boucle SpawnBeat)" % self.counters)

    def test_aucun_retour_badge_culling_ni_pool(self):
        # Le culling distance ne doit pas ressusciter un badge masqué :
        # soit il respecte un flag par item, soit le gate est le
        # GameObject (SetActive) et chaque spawn le repose (pool).
        set_visible = lib.method_body(self.ov, "SetBadgeVisible") or ""
        go_gate = "SetActive" in set_visible
        culling = lib.method_body(self.tm, "ApplyItemCulling") or ""
        culling_respects_flag = bool(re.search(
            r"badgeVisible\s*=[^;]*(?:item\.\w*(?:[Bb]adge|[Tt]utorial)"
            r"|ShowObstacleBadges)", culling))
        self.assertTrue(
            culling_respects_flag or go_gate,
            "ApplyItemCulling réactive les renderers badge à < 58 m "
            "sans flag par item et SetBadgeVisible ne coupe pas le "
            "GameObject : les badges reviendraient après le 3e obstacle")
        self.assertNotIn(
            "Badge.SetActive(true)", self.tm,
            "réactivation directe du GameObject badge hors gate spawn")
        # Flag par item éventuel : reset au rent du pool ou pose au spawn.
        flags = re.findall(
            r"public\s+bool\s+(\w*(?:[Bb]adge|[Tt]utorial)\w*)\s*;",
            self.tm)
        rent = lib.method_body(self.tm, "RentItem") or ""
        for flag in flags:
            if flag in ("BadgeVisible",):
                continue  # état culling existant, reposé par PrepareItemCulling
            self.assertTrue(
                flag in rent or flag in self.spawn_obstacle
                or flag in self.spawn_beat,
                "flag item %s ni reset dans RentItem ni posé au spawn : "
                "fuite d'état entre vies poolées" % flag)

    def test_reset_nouvelle_course(self):
        self.assertIn("_planner.Reset", self.clear_run,
                      "ClearRun ne reset plus le planner (régression)")
        reset_zone = self.clear_run
        if "ResetTutorialBadges" in self.clear_run:
            reset_zone += lib.method_body(self.tm,
                                          "ResetTutorialBadges") or ""
        reset_counters = [n for n in self.counters
                          if re.search(re.escape(n) + r"\s*=\s*0\s*;",
                                       reset_zone)]
        self.assertTrue(
            reset_counters,
            "ClearRun ne remet aucun compteur badges %s à 0 : la 2e "
            "course hériterait du compteur de la 1re (plus aucun badge "
            "tutoriel, ou badges en trop)" % self.counters)


class Layout401(unittest.TestCase):
    """Layout accueil/HUD/fin de course aux 5 formats (harness existant)."""

    def test_canvas_scaler_jamais_sous_reference(self):
        ui = lib.strip_comments(lib.read_source(UI_MANAGER))
        m = re.search(r"referenceResolution\s*=\s*new\s+Vector2\(\s*"
                      r"([\d.]+)f?\s*,\s*([\d.]+)f?\s*\)", ui)
        self.assertIsNotNone(m, "referenceResolution introuvable dans "
                                "UIManager (modèle scaler à mettre à jour)")
        ref_w, ref_h = float(m.group(1)), float(m.group(2))
        self.assertIn("MatchWidthOrHeight", ui)
        self.assertRegex(
            ui, r"aspect\s*>\s*1080f\s*/\s*1920f\s*\?\s*1f\s*:\s*0f",
            "règle match adaptatif modifiée : revalider le modèle "
            "canvas_units de qa401_lib avant de faire confiance au test")
        for width, height in lib.FORMATS:
            with self.subTest(format="%dx%d" % (width, height)):
                cw, ch, match = lib.canvas_units(width, height, ref_w, ref_h)
                self.assertGreaterEqual(
                    cw, ref_w - 0.5,
                    "canvas %.0fx%.0f (match %.0f) plus étroit que la "
                    "référence : débordement horizontal possible"
                    % (cw, ch, match))
                self.assertGreaterEqual(
                    ch, ref_h - 0.5,
                    "canvas %.0fx%.0f (match %.0f) plus court que la "
                    "référence : recouvrement haut/bas possible"
                    % (cw, ch, match))

    def test_harness_responsive_couvre_les_3_ecrans(self):
        director = lib.read_source(RESPONSIVE)
        for screen in lib.SCREENS:
            self.assertIn('Capture("%s")' % screen, director,
                          "le harness -responsive-capture ne capture "
                          "plus %s" % screen)
        self.assertIn("-responsive-capture", director)
        self.assertIn("StartRun", director)   # HUD en course réelle
        self.assertIn("GameOver", director)   # fin de course réelle

    def test_captures_baseline_400_intactes(self):
        # Baseline 4.0.0 : ne jamais écraser ; sert de preuve que le
        # harness produit bien les 3 écrans aux 5 formats.
        errors, _ = lib.check_captures(CAPTURES_400)
        self.assertEqual([], errors)

    def test_captures_401_si_presentes(self):
        present = [lib.find_capture(CAPTURES_401, fmt, screen)
                   for fmt in lib.FORMATS for screen in lib.SCREENS]
        if not any(present):
            self.skipTest(
                "captures-4.0.1/ absentes : lancer "
                "tools/qa-4.0.1/run_captures_4.0.1.sh avec le player "
                "4.0.1, puis inspecter visuellement les 15 écrans")
        errors, _ = lib.check_captures(CAPTURES_401)
        self.assertEqual(
            [], errors,
            "captures 4.0.1 partielles ou invalides (15 écrans requis : "
            "accueil/hud-course/game-over x 5 formats)")


class ContinueContract401(unittest.TestCase):
    """Continuer : anti double-débit dans GameManager (le tracker et
    ses limites pub/étoiles sont testés en C#). Ordre imposé : garde
    d'état -> offre -> contrôles -> débit -> enregistrement ->
    remboursement si échec -> reprise (état change : un 2e tap
    retombe sur la garde GameOver, jamais un 2e débit)."""

    @classmethod
    def setUpClass(cls):
        gm = lib.strip_comments(lib.read_source(
            "Assets/_Project/Scripts/Core/GameManager.cs"))
        cls.body = lib.method_body(gm, "ContinueWithMethod") or ""

    def _pos(self, needle):
        pos = self.body.find(needle)
        self.assertGreaterEqual(pos, 0, "introuvable dans "
                                "ContinueWithMethod : " + needle)
        return pos

    def test_garde_etat_avant_debit(self):
        self.assertLess(self._pos("State != GameState.GameOver"),
                        self._pos("SpendStars"),
                        "débit possible hors GameOver : double tap = "
                        "double débit")

    def test_offre_et_controles_avant_debit(self):
        debit = self._pos("SpendStars")
        self.assertLess(self._pos(".Offer("), debit)
        self.assertLess(self._pos("RemainingContinues <= 0"), debit)
        self.assertLess(self._pos("StarsAffordable"), debit)
        self.assertLess(self._pos("AdOptionAvailable"), debit)

    def test_remboursement_si_enregistrement_echoue(self):
        self.assertLess(self._pos("SpendStars"), self._pos("TryUse"))
        self.assertLess(self._pos("TryUse"), self._pos("AddStars(cost)"),
                        "pas de remboursement si TryUse refuse après débit")

    def test_reprise_apres_debit(self):
        self.assertLess(self._pos("SpendStars"), self._pos("Revive"))
        self.assertLess(self._pos("Revive"), self._pos("BeginCountdown"))


class ShopUiContract401(unittest.TestCase):
    """Boutique UI : prix/libellés depuis SubscriptionCatalog (source
    unique testée en C#), jamais de prix 3 offres codé en dur dans
    l'UI ; récompense mission affichée depuis RewardStars."""

    @classmethod
    def setUpClass(cls):
        cls.ui = lib.strip_comments(lib.read_source(UI_MANAGER))

    def test_prix_offres_depuis_catalogue(self):
        self.assertIn("PriceLabelFr", self.ui)
        self.assertIn("PriceLabelEn", self.ui)
        for hardcoded in ("3,49", "5,99", "19,99", "3.49", "5.99", "19.99"):
            self.assertNotIn(
                hardcoded, self.ui,
                "prix %s codé en dur dans UIManager : risque de "
                "divergence affiché/catalogue" % hardcoded)

    def test_recompense_mission_affichee_depuis_catalogue(self):
        self.assertIn("mission.RewardStars", self.ui)


class HeroIcons401(unittest.TestCase):
    """Icônes/portraits héros : provider 3D branché dans l'UI
    (accueil/sélection/boutique/HUD/game over), repli avatar si le
    rendu échoue, captures sélection baseline aux 5 formats."""

    def test_provider_portrait_branche(self):
        factory = lib.read_source("Assets/_Project/Scripts/UI/UiFactory.cs")
        self.assertIn("HeroPortraitProvider.GetPortraitSprite", factory)
        self.assertIn("HeroAvatarColors", factory)  # repli jamais vide
        ui = lib.read_source(UI_MANAGER)
        self.assertGreaterEqual(ui.count("UiFactory.HeroPortrait("), 5,
                                "portrait héros absent d'écrans clés")

    def test_captures_selection_baseline(self):
        errors, _ = lib.check_captures(CAPTURES_400,
                                       screens=["selection"])
        self.assertEqual([], errors)


class PerfStabilityHarness401(unittest.TestCase):
    """Perf/stabilité : harness existant présent et scripté
    (run_perf_stability.sh). Les chiffres Xvfb/rendu logiciel ne
    valent pas le Redmi : stabilité (fin propre, 0 exception) ici,
    fluidité réelle sur appareil uniquement."""

    def test_harness_perf_et_qa31_presents(self):
        probe = lib.read_source("Assets/_Project/Scripts/Tracks/PerfProbe.cs")
        self.assertIn("-perfprobe", probe)
        self.assertIn("[PerfProbe] RESUME", probe)
        qa31 = lib.read_source("Assets/_Project/Scripts/Core/Qa31Director.cs")
        self.assertIn("-qa31", qa31)

    def test_script_perf_present(self):
        script = os.path.join(lib.ROOT,
                              "tools/qa-4.0.1/run_perf_stability.sh")
        self.assertTrue(os.path.isfile(script),
                        "run_perf_stability.sh manquant")


if __name__ == "__main__":
    unittest.main(verbosity=2)
