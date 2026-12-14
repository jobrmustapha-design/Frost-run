// Tests collisions + poursuite FROST RUN (logique pure, sans Unity) :
// AABB balayée (anti-tunneling), solides infranchissables (train/mur),
// cassables seulement pour sprint/invincibilité, toit/rampe, hoverboard,
// avion, et règle « une erreur » de Givre (récupération / capture).
using System;
using PereNoelDash;

public static class CollisionTests
{
    private static ObstacleBox Box(ObstacleKind kind, float centerX,
        float baseY, float frontZ, float length, float prevFrontZ)
    {
        return CollisionLogic.BoxFor(kind, centerX, baseY,
            frontZ, frontZ + length, prevFrontZ, prevFrontZ + length, 0f);
    }

    private static bool Hit(ObstacleKind kind, float centerX, float baseY,
        float frontZ, float length, float prevFrontZ,
        float playerX, float feetY, bool sliding)
    {
        ObstacleBox box = Box(kind, centerX, baseY, frontZ, length, prevFrontZ);
        float height = sliding
            ? CollisionLogic.SlidingHeight : CollisionLogic.StandingHeight;
        return CollisionLogic.Overlaps(box, playerX, feetY, height);
    }

    private static CollisionPlayerState State(bool sprint = false,
        bool invincible = false, bool grace = false, bool shield = false,
        bool hover = false, bool window = false, bool safeLane = true,
        bool rocket = false)
    {
        CollisionPlayerState s;
        s.Sprinting = sprint;
        s.Rocketing = rocket;
        s.Invincible = invincible;
        s.Grace = grace;
        s.Shield = shield;
        s.Hoverboard = hover;
        s.ErrorWindow = window;
        s.SafeLaneAvailable = safeLane;
        return s;
    }

    public static void Run(Action<string, bool> check)
    {
        Console.WriteLine("== Collisions + poursuite (une erreur) ==");

        // ---------- Train statique : les 3 voies ----------
        // Train voie centre, front qui arrive sur le joueur au sol.
        check("train centre face au sol = contact",
            Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -0.2f, 20f, 0.6f,
                0f, 0f, false));
        check("train centre, joueur voie gauche = aucun contact",
            !Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -0.2f, 20f, 0.6f,
                -2.2f, 0f, false));
        check("train centre, joueur voie droite = aucun contact",
            !Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -0.2f, 20f, 0.6f,
                2.2f, 0f, false));
        check("train voie gauche, joueur centre = aucun contact",
            !Hit(ObstacleKind.ChristmasTrain, -2.2f, 0f, -0.2f, 20f, 0.6f,
                0f, 0f, false));
        check("train voie droite, joueur droite = contact",
            Hit(ObstacleKind.ChristmasTrain, 2.2f, 0f, -0.2f, 20f, 0.6f,
                2.2f, 0f, false));
        // Entre deux voies, le corps recouvre encore le flanc du train.
        check("entre voies (dx=1,1) contre flanc train = contact",
            Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -8f, 20f, -7.7f,
                1.1f, 0f, false));
        check("dx=1,45 dégagé du flanc train = aucun contact",
            !Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -8f, 20f, -7.7f,
                1.45f, 0f, false));
        // Corps déjà à hauteur : entrée latérale détectée (pas de plan unique).
        check("entrée latérale dans un train déjà là = contact flanc",
            Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -8f, 20f, -7.7f,
                0f, 0f, false) &&
            CollisionLogic.ContactOf(
                Box(ObstacleKind.ChristmasTrain, 0f, 0f, -8f, 20f, -7.7f),
                0f) == ContactKind.Side);
        check("front qui arrive pleine voie = contact face",
            CollisionLogic.ContactOf(
                Box(ObstacleKind.ChristmasTrain, 0f, 0f, -0.2f, 20f, 0.6f),
                0f) == ContactKind.Front);
        check("front au coin (dx=1,0) = flanc, pas face",
            CollisionLogic.ContactOf(
                Box(ObstacleKind.ChristmasTrain, 0f, 0f, -0.2f, 20f, 0.6f),
                1.0f) == ContactKind.Side);

        // ---------- Solides : jamais traversables ----------
        check("train de face sans protection = capture",
            CollisionLogic.Decide(ObstacleKind.ChristmasTrain,
                ContactKind.Front, State()).Verdict ==
                CollisionVerdict.FatalCapture);
        check("train de face en sprint Amira = capture (pas traversé)",
            CollisionLogic.Decide(ObstacleKind.ChristmasTrain,
                ContactKind.Front, State(sprint: true)).Verdict ==
                CollisionVerdict.FatalCapture);
        check("train de face invincible = capture (pas traversé)",
            CollisionLogic.Decide(ObstacleKind.ChristmasTrain,
                ContactKind.Front, State(invincible: true)).Verdict ==
                CollisionVerdict.FatalCapture);
        check("train de face en grâce = capture (pas traversé)",
            CollisionLogic.Decide(ObstacleKind.ChristmasTrain,
                ContactKind.Front, State(grace: true)).Verdict ==
                CollisionVerdict.FatalCapture);
        check("mur de face = capture",
            CollisionLogic.Decide(ObstacleKind.IceWall,
                ContactKind.Front, State()).Verdict ==
                CollisionVerdict.FatalCapture);
        check("wagon de face en fusée = capture",
            CollisionLogic.Decide(ObstacleKind.Wagon,
                ContactKind.Front, State(rocket: true)).Verdict ==
                CollisionVerdict.FatalCapture);

        CollisionDecision shieldTrain = CollisionLogic.Decide(
            ObstacleKind.ChristmasTrain, ContactKind.Front, State(shield: true));
        check("train de face + bouclier = absorbé + éjection + erreur",
            shieldTrain.Verdict == CollisionVerdict.ShieldAbsorbed &&
            shieldTrain.NeedsEject && shieldTrain.ConsumeShield &&
            shieldTrain.CountsAsError);
        CollisionDecision hoverTrain = CollisionLogic.Decide(
            ObstacleKind.ChristmasTrain, ContactKind.Front, State(hover: true));
        check("train de face + hoverboard = absorbé + éjection + erreur",
            hoverTrain.Verdict == CollisionVerdict.HoverAbsorbed &&
            hoverTrain.NeedsEject && hoverTrain.ConsumeHoverboard &&
            hoverTrain.CountsAsError);
        check("train de face + bouclier sans voie sûre = capture",
            CollisionLogic.Decide(ObstacleKind.ChristmasTrain,
                ContactKind.Front,
                State(shield: true, safeLane: false)).Verdict ==
                CollisionVerdict.FatalCapture);

        CollisionDecision sideTrain = CollisionLogic.Decide(
            ObstacleKind.ChristmasTrain, ContactKind.Side, State());
        check("flanc train = trébuchement + éjection (jamais dedans)",
            sideTrain.Verdict == CollisionVerdict.Stumbled &&
            sideTrain.NeedsEject && sideTrain.CountsAsError);
        CollisionDecision sideGrace = CollisionLogic.Decide(
            ObstacleKind.ChristmasTrain, ContactKind.Side, State(grace: true));
        check("flanc train en grâce = éjection sans 2e erreur",
            sideGrace.Verdict == CollisionVerdict.EjectedGrace &&
            sideGrace.NeedsEject && !sideGrace.CountsAsError);
        check("flanc train fenêtre proche = capture (2e erreur)",
            CollisionLogic.Decide(ObstacleKind.ChristmasTrain,
                ContactKind.Side, State(window: true)).Verdict ==
                CollisionVerdict.FatalCapture);
        check("flanc mur = trébuchement + éjection",
            CollisionLogic.Decide(ObstacleKind.IceWall,
                ContactKind.Side, State()).Verdict ==
                CollisionVerdict.Stumbled);

        // ---------- Cassables : sprint/invincibilité seulement eux ----------
        ObstacleKind[] smashable =
        {
            ObstacleKind.JumpBarrier, ObstacleKind.GiftCrates,
            ObstacleKind.FallenPine, ObstacleKind.IceBlocks,
            ObstacleKind.SlideArch, ObstacleKind.Snowman,
            ObstacleKind.GiantSnowball
        };
        bool allSmashed = true;
        foreach (ObstacleKind kind in smashable)
        {
            if (!CollisionLogic.IsSmashable(kind)) allSmashed = false;
            if (CollisionLogic.Decide(kind, ContactKind.Front,
                    State(sprint: true)).Verdict != CollisionVerdict.Smashed)
                allSmashed = false;
            if (CollisionLogic.Decide(kind, ContactKind.Front,
                    State(invincible: true)).Verdict != CollisionVerdict.Smashed)
                allSmashed = false;
        }
        check("sprint/invincibilité détruisent les 7 cassables", allSmashed);
        check("solides non cassables",
            !CollisionLogic.IsSmashable(ObstacleKind.IceWall) &&
            !CollisionLogic.IsSmashable(ObstacleKind.Wagon) &&
            !CollisionLogic.IsSmashable(ObstacleKind.ChristmasTrain) &&
            CollisionLogic.IsSolid(ObstacleKind.IceWall) &&
            CollisionLogic.IsSolid(ObstacleKind.Wagon) &&
            CollisionLogic.IsSolid(ObstacleKind.ChristmasTrain));
        check("barrière en grâce = traversée sans erreur",
            CollisionLogic.Decide(ObstacleKind.JumpBarrier,
                ContactKind.Front, State(grace: true)).Verdict ==
                CollisionVerdict.PassedGrace);
        check("barrière sans protection = trébuchement (1re erreur)",
            CollisionLogic.Decide(ObstacleKind.JumpBarrier,
                ContactKind.Front, State()).Verdict ==
                CollisionVerdict.Stumbled);
        check("barrière fenêtre proche = capture (2e erreur)",
            CollisionLogic.Decide(ObstacleKind.JumpBarrier,
                ContactKind.Front, State(window: true)).Verdict ==
                CollisionVerdict.FatalCapture);
        check("bonhomme + bouclier fenêtre proche = absorbé, pas capture",
            CollisionLogic.Decide(ObstacleKind.Snowman,
                ContactKind.Front,
                State(shield: true, window: true)).Verdict ==
                CollisionVerdict.ShieldAbsorbed);

        // ---------- Barrière saut / arche glissade / mur ----------
        check("barrière au sol = contact",
            Hit(ObstacleKind.JumpBarrier, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 0f, false));
        check("barrière sautée (pieds 1,2) = aucun contact",
            !Hit(ObstacleKind.JumpBarrier, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 1.2f, false));
        check("barrière pieds 0,6 dans le corps = contact",
            Hit(ObstacleKind.JumpBarrier, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 0.6f, false));
        check("retombée dans la barrière après le front = contact",
            Hit(ObstacleKind.JumpBarrier, 0f, 0f, -0.8f, 1f, -0.5f,
                0f, 0.2f, false));
        check("arche debout = contact tête",
            Hit(ObstacleKind.SlideArch, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 0f, false));
        check("arche en glissade = aucun contact",
            !Hit(ObstacleKind.SlideArch, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 0f, true));
        check("arche glissade relevée trop tôt (debout, corps là) = contact",
            Hit(ObstacleKind.SlideArch, 0f, 0f, -0.8f, 1f, -0.5f,
                0f, 0f, false));
        check("arche sautée au sommet (pieds 2,12) = aucun contact",
            !Hit(ObstacleKind.SlideArch, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 2.12f, false));
        check("mur au sol = contact",
            Hit(ObstacleKind.IceWall, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 0f, false));
        check("mur pieds 1,90 dans le corps = contact",
            Hit(ObstacleKind.IceWall, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 1.90f, false));
        check("mur saut normal au sommet (pieds 2,12) = aucun contact",
            !Hit(ObstacleKind.IceWall, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 2.12f, false));
        check("mur super saut (pieds 3,13) = aucun contact",
            !Hit(ObstacleKind.IceWall, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 3.13f, false));
        check("bonhomme saut normal (pieds 2,12) = aucun contact",
            !Hit(ObstacleKind.Snowman, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 2.12f, false));

        // ---------- Toit de train courable / rampe ----------
        float roof = TrackPlanner.TrainRoofHeight; // 2,55
        check("sur toit de train (pieds 2,55) = aucun contact",
            !Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -8f, 20f, -7.7f,
                0f, roof, false));
        check("atterrissage toit (pieds 2,30) = aucun contact (marche)",
            !Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -0.2f, 20f, 0.6f,
                0f, 2.30f, false));
        check("saut normal contre front train (pieds 2,12) = contact",
            Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -0.2f, 20f, 0.6f,
                0f, 2.12f, false));
        check("super saut sur toit train (pieds 3,13) = aucun contact",
            !Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -0.2f, 20f, 0.6f,
                0f, 3.13f, false));
        check("sur toit wagon (pieds 2,35) = aucun contact",
            !Hit(ObstacleKind.Wagon, 0f, 0f, -4f, 8f, -3.7f,
                0f, 2.35f, false));
        // Obstacles sur toit : seulement si le héros est sur le toit.
        check("barrière sur toit, héros sur toit au sol = contact",
            Hit(ObstacleKind.JumpBarrier, 0f, roof, -0.2f, 1f, 0.4f,
                0f, roof, false));
        check("barrière sur toit, héros au sol = aucun contact",
            !Hit(ObstacleKind.JumpBarrier, 0f, roof, -0.2f, 1f, 0.4f,
                0f, 0f, false));
        check("arche sur toit, héros au sol = aucun contact",
            !Hit(ObstacleKind.SlideArch, 0f, roof, -0.2f, 1f, 0.4f,
                0f, 0f, false));
        check("arche sur toit en glissade sur toit = aucun contact",
            !Hit(ObstacleKind.SlideArch, 0f, roof, -0.2f, 1f, 0.4f,
                0f, roof, true));

        // Rampe : top dynamique à z=0.
        ObstacleBox rampLow = CollisionLogic.BoxFor(ObstacleKind.TrainRamp,
            0f, 0f, -0.2f, 4.4f, 0.4f, 5.0f, 0.11f);
        check("entrée rampe basse au sol = aucun contact",
            !CollisionLogic.Overlaps(rampLow, 0f, 0f,
                CollisionLogic.StandingHeight));
        ObstacleBox rampMid = CollisionLogic.BoxFor(ObstacleKind.TrainRamp,
            0f, 0f, -2.3f, 2.3f, -2.0f, 2.6f, 1.28f);
        check("sur la rampe (pieds = hauteur rampe) = aucun contact",
            !CollisionLogic.Overlaps(rampMid, 0f, 1.28f,
                CollisionLogic.StandingHeight));
        check("entrée latérale rampe haute au sol = contact",
            CollisionLogic.Overlaps(rampMid, 0f, 0f,
                CollisionLogic.StandingHeight));
        // Pied de rampe : top au joueur = 0 (front encore devant),
        // jamais la hauteur de toit (régression QA 3.1 : mur 2,55 m
        // dès front < 0,30 m, choc de face au lieu de la montée).
        ObstacleBox rampFoot = CollisionLogic.BoxFor(
            ObstacleKind.TrainRamp, 0f, 0f, 0.22f, 4.82f, 0.44f,
            5.04f, 0f);
        check("pied de rampe top=0, aucun contact au sol",
            rampFoot.TopY == 0f &&
            !CollisionLogic.Overlaps(rampFoot, 0f, 0f,
                CollisionLogic.StandingHeight));
        check("rampe haute de côté = éjection, jamais capture directe",
            CollisionLogic.Decide(ObstacleKind.TrainRamp,
                ContactKind.Side, State()).Verdict ==
                CollisionVerdict.Stumbled);

        // ---------- Hoverboard / avion ----------
        // Hoverboard : pieds à +0,30, barrière non sautée = contact absorbé.
        check("hoverboard contre barrière au sol = contact",
            Hit(ObstacleKind.JumpBarrier, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 0.30f, false));
        check("hoverboard saut par-dessus barrière = aucun contact",
            !Hit(ObstacleKind.JumpBarrier, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 1.4f, false));
        check("hoverboard contre arche (pas de glissade) = contact absorbé",
            Hit(ObstacleKind.SlideArch, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 0.30f, false) &&
            CollisionLogic.Decide(ObstacleKind.SlideArch,
                ContactKind.Front, State(hover: true)).Verdict ==
                CollisionVerdict.HoverAbsorbed);
        // Avion : croisière 4,35 au-dessus de tout, décollage bas = solide.
        check("avion en croisière au-dessus train = aucun contact",
            !Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -0.2f, 20f, 0.6f,
                0f, 4.35f, false));
        check("avion en croisière au-dessus mur = aucun contact",
            !Hit(ObstacleKind.IceWall, 0f, 0f, -0.2f, 1f, 0.4f,
                0f, 4.35f, false));
        check("avion bas au décollage contre train = contact",
            Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -0.2f, 20f, 0.6f,
                0f, 1.0f, false));

        // ---------- Train arrivant + haute vitesse anti-tunneling ----------
        // Train arrivant : front visuel Ratio x plus rapide. Entre deux
        // frames le front saute de +1,2 à -1,4 (par-dessus le joueur) :
        // le balayage détecte quand même le contact.
        check("train arrivant front sauté par-dessus joueur = contact",
            Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -1.4f, 20f, 1.2f,
                0f, 0f, false));
        check("train arrivant encore loin = aucun contact",
            !Hit(ObstacleKind.ChristmasTrain, 0f, 0f, 30f, 20f, 32f,
                0f, 0f, false));
        // Haute vitesse : 44 m/s, frame 0,33 s = 14,7 m de défilement.
        // Une barrière de 1 m saute de +7 à -7,7 : détectée.
        check("anti-tunneling barrière 44 m/s frame 0,33 s = contact",
            Hit(ObstacleKind.JumpBarrier, 0f, 0f, -7.7f, 1f, 7.0f,
                0f, 0f, false));
        check("anti-tunneling mur 44 m/s = contact",
            Hit(ObstacleKind.IceWall, 0f, 0f, -7.7f, 1f, 7.0f,
                0f, 0f, false));
        check("anti-tunneling mais voie libre = aucun contact",
            !Hit(ObstacleKind.IceWall, 0f, 0f, -7.7f, 1f, 7.0f,
                2.2f, 0f, false));
        check("anti-tunneling mais saut dégagé = aucun contact",
            !Hit(ObstacleKind.JumpBarrier, 0f, 0f, -7.7f, 1f, 7.0f,
                0f, 1.2f, false));
        // Simulation frame par frame à 44 m/s / 30 fps : le front d'un
        // train traverse le joueur, contact détecté exactement une fois
        // avant que le corps ne soit entièrement passé.
        {
            float front = 30f;
            float dz = 44f / 30f;
            int contacts = 0;
            bool latched = false;
            for (int frame = 0; frame < 90 && front + 20f > -2f; frame++)
            {
                float prev = front;
                front -= dz;
                bool overlap = Hit(ObstacleKind.ChristmasTrain, 0f, 0f,
                    front, 20f, prev, 0f, 0f, false);
                if (overlap && !latched) { contacts++; latched = true; }
                if (!overlap) latched = false;
            }
            check("simulation 44 m/s 30 fps train = 1 contact verrouillé",
                contacts == 1);
        }
        // Même simulation, joueur voie adjacente : zéro contact.
        {
            float front = 30f;
            float dz = 44f / 30f;
            int contacts = 0;
            for (int frame = 0; frame < 90 && front + 20f > -2f; frame++)
            {
                float prev = front;
                front -= dz;
                if (Hit(ObstacleKind.ChristmasTrain, 0f, 0f,
                        front, 20f, prev, 2.2f, 0f, false))
                    contacts++;
            }
            check("simulation 44 m/s voie adjacente = 0 contact",
                contacts == 0);
        }

        // ---------- Poursuite : une erreur puis récupération ----------
        {
            ChaseRule chase = new ChaseRule();
            check("départ Givre FOLLOW, fenêtre fermée",
                chase.Phase == ChasePhase.Follow &&
                !chase.ErrorWindowActive && !chase.Captured);
            check("départ gap cible distancé, départ visible plus proche",
                chase.TargetGap == ChaseRule.SafeGap &&
                ChaseRule.StartGap < ChaseRule.SafeGap &&
                ChaseRule.CloseGap < ChaseRule.StartGap);
            bool captured = chase.RegisterError();
            check("1re erreur = pas capture, CATCH_UP, fenêtre ouverte",
                !captured && chase.Phase == ChasePhase.CatchUp &&
                chase.ErrorWindowActive &&
                chase.TargetGap == ChaseRule.CloseGap);
            chase.Tick(0.3f);
            check("pendant rapprochement = CATCH_UP",
                chase.Phase == ChasePhase.CatchUp);
            chase.Tick(0.7f); // 1,0 s propre
            check("Givre proche = THREATEN",
                chase.Phase == ChasePhase.Threaten &&
                chase.ErrorWindowActive);
            chase.Tick(2.0f); // 3,0 s propres
            check("course propre = RECOVER, gap cible recule",
                chase.Phase == ChasePhase.Recover &&
                chase.TargetGap > ChaseRule.CloseGap &&
                chase.TargetGap < ChaseRule.ForgiveGap &&
                chase.Recovery01 > 0.4f && chase.Recovery01 < 0.5f);
            bool forgiven = chase.Tick(4.1f); // > 7,0 s propres
            check("récupération complète = pardonné, FOLLOW",
                forgiven && chase.Phase == ChasePhase.Follow &&
                !chase.ErrorWindowActive && !chase.Captured);
            // Après pardon, une nouvelle erreur est à nouveau la 1re.
            check("erreur après pardon = à nouveau 1re erreur",
                !chase.RegisterError() && chase.ErrorWindowActive);
        }

        // ---------- Poursuite : 2 erreurs = capture ----------
        {
            ChaseRule chase = new ChaseRule();
            chase.RegisterError();
            chase.Tick(3.0f); // récupération en cours, encore proche
            bool captured = chase.RegisterError();
            check("2e erreur pendant fenêtre proche = capture ATTACK",
                captured && chase.Captured &&
                chase.Phase == ChasePhase.Attack);
            chase.BeginCapture();
            check("après bond = CAPTURE",
                chase.Phase == ChasePhase.Capture);
            check("Tick après capture ne pardonne pas",
                !chase.Tick(10f) && chase.Captured);
        }

        // ---------- Poursuite : collision fatale directe = capture ----------
        {
            ChaseRule chase = new ChaseRule();
            chase.RegisterFatal(); // mur/train de face, aucune erreur avant
            check("collision fatale directe = capture immédiate",
                chase.Captured && chase.Phase == ChasePhase.Attack &&
                !chase.ErrorWindowActive);
            chase.Revive();
            check("reprise après capture = fenêtre fermée FOLLOW",
                !chase.Captured && chase.Phase == ChasePhase.Follow &&
                !chase.ErrorWindowActive);
        }

        // Règle Mustapha : 7 s propres, aucune accélération (M6).
        {
            ChaseRule chase = new ChaseRule();
            chase.RegisterError();
            chase.BoostRecovery(100f);
            check("bonus n'accélère pas la récupération 7 s",
                chase.ErrorWindowActive && chase.Recovery01 == 0f);
            check("6,9 s propres ne pardonnent pas encore",
                !chase.Tick(6.9f) && chase.ErrorWindowActive);
            check("7,0 s propres pardonnent",
                chase.Tick(0.1f) && !chase.ErrorWindowActive);
        }

        // C1 : bouclier/hoverboard PENDANT la fenêtre = fenêtre relancée,
        // jamais capture fantôme (verdict + ChaseRule intégrés).
        {
            ChaseRule chase = new ChaseRule();
            chase.RegisterError(); // 1re erreur, fenêtre ouverte
            chase.Tick(3f);
            CollisionPlayerState st = new CollisionPlayerState
            {
                Shield = true, ErrorWindow = chase.ErrorWindowActive,
                SafeLaneAvailable = true
            };
            CollisionDecision d = CollisionLogic.Decide(
                ObstacleKind.ChristmasTrain, ContactKind.Front, st);
            check("C1 verdict bouclier pendant fenêtre = absorbé",
                d.Verdict == CollisionVerdict.ShieldAbsorbed &&
                d.CountsAsError && d.NeedsEject);
            chase.RegisterAbsorbedError();
            check("C1 absorbé relance fenêtre sans capture",
                !chase.Captured && chase.ErrorWindowActive &&
                chase.CleanSeconds == 0f &&
                chase.Phase == ChasePhase.CatchUp);
            check("C1 après absorbé, 7 s propres pardonnent",
                chase.Tick(7f) && !chase.ErrorWindowActive);
        }

        // C4 : tout FatalCapture compte comme erreur (rampe/sans voie/bouclier).
        {
            CollisionPlayerState noLane = new CollisionPlayerState
            {
                Shield = true, SafeLaneAvailable = false
            };
            CollisionDecision d = CollisionLogic.Decide(
                ObstacleKind.ChristmasTrain, ContactKind.Front, noLane);
            check("C4 bouclier sans voie sûre = fatal compté",
                d.Verdict == CollisionVerdict.FatalCapture &&
                d.CountsAsError);
            CollisionPlayerState ramp = new CollisionPlayerState
            {
                SafeLaneAvailable = false
            };
            CollisionDecision d2 = CollisionLogic.Decide(
                ObstacleKind.TrainRamp, ContactKind.Side, ramp);
            check("C4 rampe sans voie sûre = fatal compté",
                d2.Verdict == CollisionVerdict.FatalCapture &&
                d2.CountsAsError);
        }

        // C2 : obstacle SUR le toit actif même quand le héros court sur
        // le toit (l'exemption support ne couvre que le volume porteur).
        check("C2 barrière toit active héros sur toit",
            Hit(ObstacleKind.JumpBarrier, 0f, roof, -0.2f, 1f, 0.4f,
                0f, roof, false));
        check("C2 mur sur toit actif héros sur toit",
            Hit(ObstacleKind.IceWall, 0f, roof, -0.2f, 1f, 0.4f,
                0f, roof, false));
        check("C2 train porteur exempté pieds au toit",
            !Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -8f, 20f, -7.7f,
                0f, roof, false));

        // C3 : éjection puis réentrée immédiate contre le flanc =
        // nouveau contact (le push-out positionnel TrackManager sort le
        // héros chaque frame ; la logique détecte la réentrée).
        {
            bool inside = Hit(ObstacleKind.ChristmasTrain, 0f, 0f,
                -8f, 20f, -7.7f, 0.4f, 0f, false);
            bool pushedOut = !Hit(ObstacleKind.ChristmasTrain, 0f, 0f,
                -8f, 20f, -7.7f, 1.45f, 0f, false);
            bool reentry = Hit(ObstacleKind.ChristmasTrain, 0f, 0f,
                -8f, 20f, -7.7f, 1.1f, 0f, false);
            check("C3 dedans -> push-out -> réentrée détectée",
                inside && pushedOut && reentry);
            CollisionDecision d = CollisionLogic.Decide(
                ObstacleKind.ChristmasTrain, ContactKind.Side,
                State(grace: true));
            check("C3 réentrée en grâce = éjection, jamais traversée",
                d.Verdict == CollisionVerdict.EjectedGrace &&
                d.NeedsEject);
        }

        // M4 : PrevBox invalidée (prev = courant) = aucun balayage
        // fantôme depuis une position périmée lointaine.
        check("M4 prev=courant loin derrière = aucun contact fantôme",
            !Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -25f, 20f, -25f,
                0f, 0f, false));
        check("M4 prev périmé devant aurait balayé (contraste)",
            Hit(ObstacleKind.ChristmasTrain, 0f, 0f, -25f, 20f, 5f,
                0f, 0f, false));

        // M7 : bouclier + hoverboard simultanés = UNE seule source
        // consommée par choc (hoverboard prioritaire).
        {
            CollisionDecision d = CollisionLogic.Decide(
                ObstacleKind.JumpBarrier, ContactKind.Front,
                State(shield: true, hover: true));
            check("M7 cassable bouclier+hover = hover seul consommé",
                d.Verdict == CollisionVerdict.HoverAbsorbed &&
                d.ConsumeHoverboard && !d.ConsumeShield);
            CollisionDecision d2 = CollisionLogic.Decide(
                ObstacleKind.ChristmasTrain, ContactKind.Front,
                State(shield: true, hover: true));
            check("M7 solide bouclier+hover = hover seul consommé",
                d2.Verdict == CollisionVerdict.HoverAbsorbed &&
                d2.ConsumeHoverboard && !d2.ConsumeShield &&
                d2.NeedsEject);
        }

        // M1 (formule horizon) : 0,8 s à 44 m/s = 35,2 m > 6 m fixes.
        check("M1 horizon éjection temporel 0,8 s",
            Math.Max(6.0f, 44f * 0.8f) > 35f &&
            Math.Max(6.0f, 11f * 0.8f) > 8f);

        // ---------- Revues C2/C3/M1/M3/M5 : helpers purs ----------
        // C2 : seuls rampe/train/wagon hors toit sont porteurs.
        check("C2 porteurs support = rampe/train/wagon seulement",
            CollisionLogic.IsSupportCarrier(ObstacleKind.TrainRamp, false) &&
            CollisionLogic.IsSupportCarrier(ObstacleKind.ChristmasTrain, false) &&
            CollisionLogic.IsSupportCarrier(ObstacleKind.Wagon, false) &&
            !CollisionLogic.IsSupportCarrier(ObstacleKind.IceWall, false) &&
            !CollisionLogic.IsSupportCarrier(ObstacleKind.Snowman, false) &&
            !CollisionLogic.IsSupportCarrier(ObstacleKind.SlideArch, false) &&
            !CollisionLogic.IsSupportCarrier(ObstacleKind.JumpBarrier, true) &&
            !CollisionLogic.IsSupportCarrier(ObstacleKind.ChristmasTrain, true));
        // C3 : push-out toujours hors volume et sur la piste (2,2 m).
        {
            float lane = 2.2f;
            float centre = CollisionLogic.PushOutX(0.4f, 0f, 1.01f, lane);
            float edgeOuter = CollisionLogic.PushOutX(2.9f, 2.2f, 1.01f, lane);
            float edgeCentre = CollisionLogic.PushOutX(2.2f, 2.2f, 1.01f, lane);
            float edgeInner = CollisionLogic.PushOutX(1.2f, 2.2f, 1.01f, lane);
            float leftOuter = CollisionLogic.PushOutX(-2.9f, -2.2f, 1.01f, lane);
            check("C3 push-out centre hors volume",
                Math.Abs(centre) >= 1.35f && Math.Abs(centre) <= lane);
            check("C3 push-out train de bord côté extérieur -> intérieur piste",
                edgeOuter < 0.85f && Math.Abs(edgeOuter - 2.2f) >= 1.35f);
            check("C3 push-out train de bord centré -> hors volume sur piste",
                Math.Abs(edgeCentre - 2.2f) >= 1.35f &&
                Math.Abs(edgeCentre) <= lane);
            check("C3 push-out flanc intérieur inchangé",
                Math.Abs(edgeInner - 0.81f) < 0.01f);
            check("C3 push-out bord gauche symétrique",
                leftOuter > -0.85f && Math.Abs(leftOuter + 2.2f) >= 1.35f);
        }
        // M1 : direction d'éjection + horizon avec ratio train arrivant.
        check("M1 éjection décalé droite = droite seulement",
            CollisionLogic.EjectDirectionAllowed(0.8f, 1) &&
            !CollisionLogic.EjectDirectionAllowed(0.8f, -1) &&
            CollisionLogic.EjectDirectionAllowed(-0.8f, -1) &&
            !CollisionLogic.EjectDirectionAllowed(-0.8f, 1) &&
            CollisionLogic.EjectDirectionAllowed(0f, 1) &&
            CollisionLogic.EjectDirectionAllowed(0f, -1));
        check("M1 horizon solide 44 m/s = 35,2 m, arrivant ratio 1,4 = 49,3 m",
            Math.Abs(CollisionLogic.EjectHorizon(44f, 1f, true) - 35.2f) < 0.01f &&
            Math.Abs(CollisionLogic.EjectHorizon(44f, 1.4f, true) - 49.28f) < 0.01f &&
            CollisionLogic.EjectHorizon(11f, 1f, true) >= 8.8f &&
            CollisionLogic.EjectHorizon(44f, 1.4f, false) == 0.45f);
        // M3 : priorité d'arbitrage un-contact-par-frame.
        check("M3 priorité front solide > flanc > rampe > cassable",
            CollisionLogic.ContactPriority(ObstacleKind.ChristmasTrain,
                ContactKind.Front) >
            CollisionLogic.ContactPriority(ObstacleKind.ChristmasTrain,
                ContactKind.Side) &&
            CollisionLogic.ContactPriority(ObstacleKind.IceWall,
                ContactKind.Side) >
            CollisionLogic.ContactPriority(ObstacleKind.TrainRamp,
                ContactKind.Side) &&
            CollisionLogic.ContactPriority(ObstacleKind.TrainRamp,
                ContactKind.Side) >
            CollisionLogic.ContactPriority(ObstacleKind.JumpBarrier,
                ContactKind.Front));
        // M5 : re-ramassage avion en vol sans reset de phase.
        {
            float total;
            float remaining = CollisionLogic.JetTimerRefresh(
                5f, 3f, 8f, out total);
            check("M5 avion re-ramassé : restant prolongé, phase conservée",
                remaining == 8f && total == 13f &&
                total - remaining == 5f);
            float total2;
            float remaining2 = CollisionLogic.JetTimerRefresh(
                1f, 7f, 8f, out total2);
            check("M5 avion re-ramassé tôt : pas de raccourcissement",
                remaining2 == 8f && total2 == 9f);
        }

        // ---------- Exhaustivité Decide (C1/C4/M7, une erreur) ----------
        {
            ObstacleKind[] kinds = (ObstacleKind[])Enum.GetValues(
                typeof(ObstacleKind));
            bool fatalAlwaysCounted = true;
            bool solidNeverSmashedOrGrace = true;
            bool absorbedSingleSource = true;
            bool absorbedNeverFatalWithLane = true;
            for (int k = 0; k < kinds.Length; k++)
            for (int c = 0; c < 2; c++)
            for (int mask = 0; mask < 128; mask++)
            {
                CollisionPlayerState st = new CollisionPlayerState
                {
                    Sprinting = (mask & 1) != 0,
                    Rocketing = (mask & 2) != 0,
                    Invincible = (mask & 4) != 0,
                    Grace = (mask & 8) != 0,
                    Shield = (mask & 16) != 0,
                    Hoverboard = (mask & 32) != 0,
                    ErrorWindow = (mask & 64) != 0,
                    SafeLaneAvailable = true
                };
                CollisionDecision d = CollisionLogic.Decide(kinds[k],
                    (ContactKind)c, st);
                if (d.Verdict == CollisionVerdict.FatalCapture &&
                    !d.CountsAsError)
                    fatalAlwaysCounted = false;
                if (CollisionLogic.IsSolid(kinds[k]) &&
                    (d.Verdict == CollisionVerdict.Smashed ||
                     d.Verdict == CollisionVerdict.PassedGrace))
                    solidNeverSmashedOrGrace = false;
                if (d.ConsumeShield && d.ConsumeHoverboard)
                    absorbedSingleSource = false;
                if ((st.Shield || st.Hoverboard) &&
                    !st.Sprinting && !st.Rocketing && !st.Invincible &&
                    !st.Grace &&
                    d.Verdict == CollisionVerdict.FatalCapture)
                    absorbedNeverFatalWithLane = false;
            }
            check("C4 exhaustif : tout FatalCapture compte comme erreur",
                fatalAlwaysCounted);
            check("solides exhaustif : jamais détruits ni grâce-traversés",
                solidNeverSmashedOrGrace);
            check("M7 exhaustif : jamais bouclier+hoverboard consommés ensemble",
                absorbedSingleSource);
            check("C1 exhaustif : protection + voie sûre = jamais fatal",
                absorbedNeverFatalWithLane);
        }

        // Poursuite : absorbés répétés pendant la fenêtre, puis 2e
        // erreur non absorbée = capture ; fatal idempotent.
        {
            ChaseRule chase = new ChaseRule();
            chase.RegisterError();
            chase.Tick(6f);
            chase.RegisterAbsorbedError(); // fenêtre relancée à 0
            chase.Tick(6f);
            chase.RegisterAbsorbedError();
            check("C1 absorbés répétés : jamais capture, fenêtre relancée",
                !chase.Captured && chase.ErrorWindowActive &&
                chase.CleanSeconds == 0f);
            check("après absorbé, erreur non absorbée = capture",
                chase.RegisterError() && chase.Captured);
            int errors = chase.ErrorsThisRun;
            chase.RegisterFatal();
            check("C4 RegisterFatal post-capture idempotent",
                chase.ErrorsThisRun == errors && chase.Captured);
        }
        // Flanc solide en grâce pendant la fenêtre : éjection sans
        // capture ni nouvelle erreur (la grâce évite la chaîne).
        {
            CollisionDecision d = CollisionLogic.Decide(
                ObstacleKind.ChristmasTrain, ContactKind.Side,
                State(grace: true, window: true));
            check("flanc grâce+fenêtre = éjection, pas capture",
                d.Verdict == CollisionVerdict.EjectedGrace &&
                d.NeedsEject && !d.CountsAsError);
        }
    }
}
