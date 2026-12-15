// Tests logiques ELARUSH mythiques (Agent 4 gameplay/pouvoirs) :
// Elaphe dash étoilé + aimant, Arsalan bouclier comète 2 charges +
// double saut. Valident la logique pure réellement consommée par
// PlayerController/EffectsManager (HeroPowerLogic + CharacterCatalog
// + CollisionLogic), sans Unity : dotnet run --project tools/logic-tests
using System;
using PereNoelDash;

public static class ElapheArsalanTests
{
    private static bool Near(float a, float b)
    {
        return Math.Abs(a - b) < 0.001f;
    }

    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("== ELARUSH mythiques : Elaphe / Arsalan ==");
        CharacterDefinition elaphe = CharacterCatalog.Get(CharacterId.Elaphe);
        CharacterDefinition arsalan = CharacterCatalog.Get(CharacterId.Arsalan);
        CharacterPowerModifiers em = elaphe.Modifiers;
        CharacterPowerModifiers am = arsalan.Modifiers;

        // --- Identité catalogue (état réel : 5/6, abonnement) ---
        check("Elaphe id 5 / Arsalan id 6",
            (int)CharacterId.Elaphe == 5 && (int)CharacterId.Arsalan == 6);
        check("pouvoirs StarDash / CometShield",
            elaphe.Power == CharacterPower.StarDash
            && arsalan.Power == CharacterPower.CometShield);
        check("abonnement requis les deux",
            elaphe.RequiresSubscription && arsalan.RequiresSubscription);
        check("proxys legacy Amira / Niko",
            CharacterCatalog.ToLegacyHero(CharacterId.Elaphe) == HeroId.Amira
            && CharacterCatalog.ToLegacyHero(CharacterId.Arsalan) == HeroId.Niko);

        // --- Elaphe : dash 4 s, cooldown 4 s, aimant 9 s / rayon 9 ---
        check("Elaphe dash durée catalogue 4 s",
            Near(HeroPowerLogic.AbilityDuration(em, 4f), 4f));
        check("Elaphe cooldown catalogue 4 s (anti-spam)",
            Near(HeroPowerLogic.AbilityCooldown(em, 4f), 4f));
        check("Elaphe compagnon = aimant",
            HeroPowerLogic.CompanionFor(CharacterId.Elaphe)
                == MythicCompanion.Magnet
            && HeroPowerLogic.IsCompanionGrant(
                CharacterId.Elaphe, MythicCompanion.Magnet)
            && !HeroPowerLogic.IsCompanionGrant(
                CharacterId.Elaphe, MythicCompanion.Shield));
        check("Elaphe aimant compagnon 9 s / rayon 9",
            Near(HeroPowerLogic.CompanionDuration(em, MythicCompanion.Magnet), 9f)
            && Near(HeroPowerLogic.MagnetRadius(em, 9f), 9f));
        check("Elaphe sprint invincible catalogue + x1,45",
            em.SprintInvincible && Near(em.SprintSpeedMultiplier, 1.45f)
            && Near(HeroPowerLogic.HeroSprintRatio(em, true, 1.4f),
                1.45f / 1.4f)
            && Near(HeroPowerLogic.HeroSprintRatio(em, false, 1.4f), 1f));
        check("Elaphe vitesse base x1,08 / score x1,15 / saut x1,04",
            Near(HeroPowerLogic.BaseSpeedFactor(em), 1.08f)
            && Near(HeroPowerLogic.ScoreFactor(em), 1.15f)
            && Near(HeroPowerLogic.JumpVelocity(12f, em), 12f * 1.04f));

        // Dash = sprint CollisionLogic : cassables détruits, solides
        // toujours réels (jamais de traversée de train/mur).
        CollisionPlayerState dash = new CollisionPlayerState();
        dash.Sprinting = true;
        dash.SafeLaneAvailable = true;
        check("dash Elaphe détruit un cassable sans erreur Givre",
            CollisionLogic.Decide(ObstacleKind.JumpBarrier,
                ContactKind.Front, dash).Verdict == CollisionVerdict.Smashed
            && !CollisionLogic.Decide(ObstacleKind.GiftCrates,
                ContactKind.Front, dash).CountsAsError);
        check("dash Elaphe ne traverse pas un train de face",
            CollisionLogic.Decide(ObstacleKind.ChristmasTrain,
                ContactKind.Front, dash).Verdict
                == CollisionVerdict.FatalCapture);
        check("dash Elaphe ne traverse pas un mur de glace",
            CollisionLogic.Decide(ObstacleKind.IceWall,
                ContactKind.Front, dash).Verdict
                == CollisionVerdict.FatalCapture);

        // --- Arsalan : bouclier 2 charges 14 s, double saut passif ---
        check("Arsalan activation 8 s / cooldown 4 s",
            Near(HeroPowerLogic.AbilityDuration(am, 8f), 8f)
            && Near(HeroPowerLogic.AbilityCooldown(am, 4f), 4f));
        check("Arsalan timer charge bouclier 14 s (pas 8)",
            Near(HeroPowerLogic.ShieldTimer(am, 8f), 14f));
        check("Arsalan compagnon = 2e charge bouclier 14 s",
            HeroPowerLogic.CompanionFor(CharacterId.Arsalan)
                == MythicCompanion.Shield
            && Near(HeroPowerLogic.CompanionDuration(
                am, MythicCompanion.Shield), 14f));
        check("Arsalan 2 charges promises, 2 sources actives max",
            HeroPowerLogic.MaxShieldCharges(am) == 2
            && HeroPowerLogic.ActiveShieldCharges(true, true) == 2
            && HeroPowerLogic.ActiveShieldCharges(true, false) == 1
            && HeroPowerLogic.ActiveShieldCharges(false, false) == 0);
        check("Niko reste à 1 charge / timer 8 s",
            HeroPowerLogic.MaxShieldCharges(
                CharacterCatalog.Get(CharacterId.Niko).Modifiers) == 1
            && Near(HeroPowerLogic.ShieldTimer(
                CharacterCatalog.Get(CharacterId.Niko).Modifiers, 8f), 8f));

        // Deux chocs absorbés distincts, chacun compte une erreur
        // (Givre proche) et consomme une seule charge ; le 3e sans
        // bouclier pendant la fenêtre = capture (poursuite réelle).
        CollisionPlayerState shielded = new CollisionPlayerState();
        shielded.Shield = true;
        shielded.SafeLaneAvailable = true;
        CollisionDecision hit1 = CollisionLogic.Decide(
            ObstacleKind.JumpBarrier, ContactKind.Front, shielded);
        shielded.ErrorWindow = true; // fenêtre Givre ouverte par le choc 1
        CollisionDecision hit2 = CollisionLogic.Decide(
            ObstacleKind.ChristmasTrain, ContactKind.Front, shielded);
        check("Arsalan choc 1 absorbé (charge 1, Givre proche)",
            hit1.Verdict == CollisionVerdict.ShieldAbsorbed
            && hit1.ConsumeShield && hit1.CountsAsError);
        check("Arsalan choc 2 train absorbé + éjection (charge 2)",
            hit2.Verdict == CollisionVerdict.ShieldAbsorbed
            && hit2.ConsumeShield && hit2.NeedsEject);
        CollisionPlayerState bare = new CollisionPlayerState();
        bare.ErrorWindow = true;
        bare.SafeLaneAvailable = true;
        check("sans charge restante, 2e erreur fenêtre = capture",
            CollisionLogic.Decide(ObstacleKind.JumpBarrier,
                ContactKind.Front, bare).Verdict
                == CollisionVerdict.FatalCapture);

        check("Arsalan double saut passif (ExtraJumps 1)",
            HeroPowerLogic.ExtraJumps(am, false, false) == 1
            && HeroPowerLogic.ExtraJumps(am, true, false) == 2
            && HeroPowerLogic.ExtraJumps(em, false, false) == 0);
        check("Arsalan vitesse x1,03 / score x1,10 / saut x1,08",
            Near(HeroPowerLogic.BaseSpeedFactor(am), 1.03f)
            && Near(HeroPowerLogic.ScoreFactor(am), 1.10f)
            && Near(HeroPowerLogic.JumpVelocity(12f, am), 12f * 1.08f));

        // --- Anti-abus / robustesse des bornes ---
        CharacterPowerModifiers broken = new CharacterPowerModifiers();
        check("modifiers absents = neutres (pas de héros figé)",
            Near(HeroPowerLogic.BaseSpeedFactor(broken), 1f)
            && Near(HeroPowerLogic.JumpVelocity(12f, broken), 12f)
            && Near(HeroPowerLogic.ScoreFactor(broken), 1f));
        CharacterPowerModifiers abusive = em;
        abusive.AbilityDuration = 999f;
        abusive.AbilityCooldown = 0.01f;
        abusive.SprintSpeedMultiplier = 9f;
        abusive.ShieldCharges = 99;
        abusive.ExtraJumps = 99;
        check("bornes anti-abus durée/cooldown/sprint/charges/sauts",
            HeroPowerLogic.AbilityDuration(abusive, 4f)
                <= HeroPowerLogic.MaxAbilityDuration
            && HeroPowerLogic.AbilityCooldown(abusive, 4f)
                >= HeroPowerLogic.MinAbilityCooldown
            && HeroPowerLogic.HeroSprintRatio(abusive, true, 1.4f) <= 1.15f
            && HeroPowerLogic.MaxShieldCharges(abusive)
                <= HeroPowerLogic.MaxShieldChargesCap
            && HeroPowerLogic.ExtraJumps(abusive, true, true)
                <= HeroPowerLogic.MaxExtraJumpsCap);
        check("compagnon réservé aux mythiques",
            HeroPowerLogic.CompanionFor(CharacterId.Niko)
                == MythicCompanion.None
            && HeroPowerLogic.CompanionFor(CharacterId.Amira)
                == MythicCompanion.None
            && HeroPowerLogic.CompanionFor(CharacterId.Santa)
                == MythicCompanion.None);

        // --- Traînées signature bornées ---
        bool blendOk = true;
        for (int i = 0; i <= 40; i++)
        {
            float blend = HeroPowerLogic.TrailBlend01(i * 0.13f);
            if (blend < 0f || blend > 1f) blendOk = false;
        }
        check("TrailBlend01 toujours dans 0..1", blendOk);
    }
}
