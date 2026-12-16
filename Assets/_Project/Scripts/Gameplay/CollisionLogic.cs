using System;

namespace PereNoelDash
{
    /// <summary>
    /// LOGIQUE PURE des collisions FROST RUN (aucun UnityEngine : testée
    /// hors éditeur dans tools/logic-tests, comme TrackPlanner).
    ///
    /// Le jeu n'utilise AUCUN collider physique : le joueur est fixe en
    /// z = 0 et le monde défile. La collision est donc une AABB logique
    /// évaluée CHAQUE frame, avec balayage en Z (intervalle couvert entre
    /// la position précédente et la position courante de l'obstacle) :
    ///  - aucun tunneling, même à 44 m/s, frame de 0,33 s ou train
    ///    arrivant dont le front visuel avance Ratio fois plus vite ;
    ///  - aucun « plan unique » au front : retomber dans le corps d'un
    ///    obstacle, changer de voie contre le flanc d'un train ou
    ///    redescendre d'un toit contre un wagon sont détectés tant que
    ///    les boîtes se recouvrent.
    ///
    /// RÈGLES (cahier V4 + précision Mustapha « une erreur ») :
    ///  - Solides infranchissables : mur de glace, wagon, train. Ni le
    ///    sprint d'Amira, ni l'invincibilité, ni la fusée, ni la grâce
    ///    post-choc ne les traversent. Face (front, pleine voie) =
    ///    capture immédiate, sauf bouclier/hoverboard qui absorbent UN
    ///    choc avec éjection latérale vers une voie sûre. Flanc =
    ///    trébuchement + éjection (le héros ne reste jamais DANS le
    ///    volume du train).
    ///  - Cassables : barrières, caisses, sapin, blocs, arche, bonhomme,
    ///    boule. Sprint/invincibilité/fusée les détruisent, la grâce les
    ///    laisse passer, bouclier/hoverboard absorbent.
    ///  - Une erreur non fatale fait revenir Givre proche (fenêtre de
    ///    récupération) ; une 2e erreur pendant cette fenêtre = capture.
    ///    Courir proprement jusqu'au bout de la fenêtre le distance et
    ///    pardonne l'erreur. Voir <see cref="ChaseRule"/>.
    /// </summary>
    public enum ContactKind
    {
        Front = 0, // le front de l'obstacle arrive sur le joueur (face)
        Side = 1   // le corps est déjà à hauteur du joueur (flanc/retombée)
    }

    /// <summary>Décision de collision (avant effets visuels/sonores).</summary>
    public enum CollisionVerdict
    {
        Smashed = 0,        // cassable détruit (sprint/invincibilité/fusée)
        PassedGrace = 1,    // cassable traversé pendant la grâce
        ShieldAbsorbed = 2, // bouclier consommé (+ éjection si solide)
        HoverAbsorbed = 3,  // hoverboard consommé (+ éjection si solide)
        Stumbled = 4,       // trébuchement, erreur comptée, Givre se rapproche
        EjectedGrace = 5,   // flanc solide pendant la grâce : éjection, pas d'erreur
        FatalCapture = 6    // capture par Givre + game over
    }

    /// <summary>État du joueur au moment du contact (entrée de la décision).</summary>
    public struct CollisionPlayerState
    {
        public bool Sprinting;      // pouvoir d'Amira
        public bool Rocketing;      // fusée de Noël
        public bool Invincible;     // invincibilité temporaire / anneau boost
        public bool Grace;          // grâce post-choc / reprise
        public bool Shield;         // bouclier de glace disponible
        public bool Hoverboard;     // hoverboard actif (absorbe un choc)
        public bool ErrorWindow;    // Givre est proche (une erreur déjà utilisée)
        public bool SafeLaneAvailable; // voie d'éjection libre (solides)
    }

    public struct CollisionDecision
    {
        public CollisionVerdict Verdict;
        public bool NeedsEject;     // sortir latéralement du volume solide
        public bool CountsAsError;  // ouvre/ferme la fenêtre Givre
        public bool ConsumeShield;
        public bool ConsumeHoverboard;
    }

    /// <summary>Boîte logique d'un obstacle (repère monde, joueur en z = 0).</summary>
    public struct ObstacleBox
    {
        public ObstacleKind Kind;
        public float CenterX;
        public float HalfWidth;
        public float BottomY;
        public float TopY;
        public float FrontZ;     // z courant du front (-Z)
        public float BackZ;      // z courant de l'arrière (+Z)
        public float PrevFrontZ; // front à la frame précédente (balayage)
        public float PrevBackZ;
    }

    public static class CollisionLogic
    {
        // Boîte du héros : demi-largeur/profondeur et hauteurs de posture.
        public const float PlayerHalfWidth = 0.34f;
        public const float PlayerHalfDepth = 0.30f;
        public const float StandingHeight = 1.52f;
        public const float SlidingHeight = 0.72f;

        /// <summary>
        /// Tolérance de « marche » sur le dessus d'un solide : pieds à
        /// moins de 0,35 m sous le toit = on monte/atterrit sur le toit
        /// (rampe, wagon en super saut), pas un choc. En dessous, le
        /// torse est contre le flanc/le front : contact réel.
        /// </summary>
        public const float StepUpTolerance = 0.35f;

        /// <summary>dx au-delà duquel un contact de front est un coin (flanc).</summary>
        public const float CornerDx = 0.75f;

        /// <summary>Solide infranchissable : jamais détruit ni traversé.</summary>
        public static bool IsSolid(ObstacleKind kind)
        {
            return kind == ObstacleKind.IceWall ||
                   kind == ObstacleKind.Wagon ||
                   kind == ObstacleKind.ChristmasTrain;
        }

        /// <summary>Long (train/wagon) : le corps occupe la voie longtemps.</summary>
        public static bool IsLong(ObstacleKind kind)
        {
            return kind == ObstacleKind.Wagon ||
                   kind == ObstacleKind.ChristmasTrain;
        }

        /// <summary>Cassable par sprint/invincibilité/fusée.</summary>
        public static bool IsSmashable(ObstacleKind kind)
        {
            switch (kind)
            {
                case ObstacleKind.JumpBarrier:
                case ObstacleKind.GiftCrates:
                case ObstacleKind.FallenPine:
                case ObstacleKind.IceBlocks:
                case ObstacleKind.SlideArch:
                case ObstacleKind.Snowman:
                case ObstacleKind.GiantSnowball:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Dimensions logiques calées sur les visuels d'ObstacleFactory
        /// (largeurs ~1,9-2,0 m, toits train 2,55 / wagon 2,35, mur 2,18,
        /// barrière ~0,92, bas d'arche ~1,02). baseY = sol ou toit porteur.
        /// Pour TrainRamp, topYOverride = hauteur de la rampe à z = 0.
        /// </summary>
        public static ObstacleBox BoxFor(ObstacleKind kind, float centerX,
            float baseY, float frontZ, float backZ,
            float prevFrontZ, float prevBackZ, float topYOverride)
        {
            ObstacleBox box;
            box.Kind = kind;
            box.CenterX = centerX;
            box.FrontZ = frontZ;
            box.BackZ = backZ;
            box.PrevFrontZ = prevFrontZ;
            box.PrevBackZ = prevBackZ;
            box.BottomY = baseY;
            switch (kind)
            {
                case ObstacleKind.JumpBarrier:
                    box.HalfWidth = 0.98f; box.TopY = baseY + 0.92f; break;
                case ObstacleKind.GiftCrates:
                    box.HalfWidth = 0.95f; box.TopY = baseY + 0.95f; break;
                case ObstacleKind.FallenPine:
                    box.HalfWidth = 1.00f; box.TopY = baseY + 0.85f; break;
                case ObstacleKind.IceBlocks:
                    box.HalfWidth = 0.95f; box.TopY = baseY + 1.05f; break;
                case ObstacleKind.SlideArch:
                    box.HalfWidth = 0.98f;
                    box.BottomY = baseY + 1.02f; box.TopY = baseY + 2.15f;
                    break;
                case ObstacleKind.Snowman:
                    box.HalfWidth = 0.85f; box.TopY = baseY + 1.95f; break;
                case ObstacleKind.GiantSnowball:
                    box.HalfWidth = 0.95f; box.TopY = baseY + 1.90f; break;
                case ObstacleKind.IceWall:
                    box.HalfWidth = 1.00f; box.TopY = baseY + 2.18f; break;
                case ObstacleKind.Wagon:
                    box.HalfWidth = 1.01f; box.TopY = baseY + 2.35f; break;
                case ObstacleKind.ChristmasTrain:
                    box.HalfWidth = 1.01f;
                    box.TopY = baseY + TrackPlanner.TrainRoofHeight;
                    break;
                case ObstacleKind.TrainRamp:
                    // Hauteur AU JOUEUR (0 au pied de la rampe) : ne
                    // jamais retomber sur la hauteur de toit, sinon le
                    // pied de rampe devient un mur de 2,55 m dès que le
                    // front entre dans la demi-profondeur du héros
                    // (échec QA rampe-toit 3.1, choc de face à 0,22 m).
                    box.HalfWidth = 0.95f;
                    box.TopY = baseY + Math.Max(0f, topYOverride);
                    break;
                default:
                    box.HalfWidth = 0.95f; box.TopY = baseY + 1.0f; break;
            }
            return box;
        }

        /// <summary>
        /// Recouvrement AABB balayé en Z entre l'obstacle et le héros
        /// (centre x = playerX, pieds = feetY, hauteur de posture).
        /// Le balayage couvre [FrontZ, PrevBackZ] : un obstacle qui saute
        /// par-dessus le joueur en une frame (vitesse, hitch, train
        /// arrivant) est quand même détecté.
        /// </summary>
        public static bool Overlaps(ObstacleBox box, float playerX,
            float feetY, float playerHeight)
        {
            // Z balayé : l'intervalle couvert pendant la frame doit
            // croiser la profondeur du héros autour de z = 0.
            float sweptFront = Math.Min(box.FrontZ, box.PrevFrontZ);
            float sweptBack = Math.Max(box.BackZ, box.PrevBackZ);
            if (sweptFront > PlayerHalfDepth || sweptBack < -PlayerHalfDepth)
                return false;

            // X : les boîtes doivent se recouvrir (pas seulement la voie).
            if (Math.Abs(playerX - box.CenterX) >=
                box.HalfWidth + PlayerHalfWidth)
                return false;

            float headY = feetY + playerHeight;
            if (box.Kind == ObstacleKind.SlideArch)
            {
                // Suspendue : contact si la tête est dans la bande de
                // l'arche (glissade = tête sous le bas, saut par-dessus
                // au sommet = pieds au-dessus du haut).
                return headY > box.BottomY + 0.05f &&
                       feetY < box.TopY - 0.10f;
            }
            if (IsSolid(box.Kind) || box.Kind == ObstacleKind.TrainRamp ||
                box.Kind == ObstacleKind.Snowman ||
                box.Kind == ObstacleKind.GiantSnowball)
            {
                // Plein : contact si le torse est contre le corps. Pieds
                // près du toit = montée/atterrissage sur le toit, pas
                // un choc ; tête sous la base (obstacle sur toit, héros
                // au sol) = aucun contact. Tolérance réduite pour les
                // pleins courts (mur/bonhomme/boule, pas de toit courable).
                float tolerance = IsLong(box.Kind) ||
                    box.Kind == ObstacleKind.TrainRamp
                    ? StepUpTolerance : 0.12f;
                return feetY < box.TopY - tolerance &&
                       headY > box.BottomY + 0.05f;
            }
            // Bas (saut) : contact si les pieds n'ont pas dégagé le haut
            // (petite tolérance de jeu) et si le corps est dans la bande.
            return feetY < box.TopY - 0.15f &&
                   headY > box.BottomY + 0.05f;
        }

        /// <summary>
        /// Nature du contact : face si le front était encore devant le
        /// héros à la frame précédente ET si le héros est substantiellement
        /// dans la voie ; sinon flanc/coin/retombée dans le corps.
        /// </summary>
        public static ContactKind ContactOf(ObstacleBox box, float playerX)
        {
            bool frontArriving = box.PrevFrontZ > PlayerHalfDepth &&
                                 box.FrontZ <= PlayerHalfDepth;
            bool inLane = Math.Abs(playerX - box.CenterX) < CornerDx;
            return frontArriving && inLane ? ContactKind.Front : ContactKind.Side;
        }

        /// <summary>Décision complète pour un contact avéré.</summary>
        public static CollisionDecision Decide(ObstacleKind kind,
            ContactKind contact, CollisionPlayerState state)
        {
            CollisionDecision d;
            d.Verdict = CollisionVerdict.Stumbled;
            d.NeedsEject = false;
            d.CountsAsError = false;
            d.ConsumeShield = false;
            d.ConsumeHoverboard = false;

            if (IsSmashable(kind))
            {
                // CERTAINS obstacles seulement : les cassables.
                if (state.Sprinting || state.Rocketing || state.Invincible)
                {
                    d.Verdict = CollisionVerdict.Smashed;
                    return d;
                }
                if (state.Grace)
                {
                    d.Verdict = CollisionVerdict.PassedGrace;
                    return d;
                }
                if (state.Hoverboard)
                {
                    d.Verdict = CollisionVerdict.HoverAbsorbed;
                    d.ConsumeHoverboard = true;
                    d.CountsAsError = true; // Givre revient proche
                    return d;
                }
                if (state.Shield)
                {
                    d.Verdict = CollisionVerdict.ShieldAbsorbed;
                    d.ConsumeShield = true;
                    d.CountsAsError = true;
                    return d;
                }
                d.Verdict = state.ErrorWindow
                    ? CollisionVerdict.FatalCapture
                    : CollisionVerdict.Stumbled;
                d.CountsAsError = true;
                return d;
            }

            // ---- Solide (mur / wagon / train / rampe haute) ----
            // Jamais détruit, jamais traversé : sprint, invincibilité,
            // fusée et grâce ne changent rien à la solidité.
            bool face = contact == ContactKind.Front &&
                        kind != ObstacleKind.TrainRamp;

            // Flanc/rampe pendant la grâce : éjection SANS consommer
            // bouclier/véhicule et sans erreur, exactement comme sans
            // protection (EjectedGrace plus bas). Avant, avoir un
            // bouclier en grâce coûtait la charge + une erreur là où
            // ne rien avoir ne coûtait rien : protection pénalisée.
            // Le front, lui, reste fatal sans protection : la grâce
            // seule ne sauve jamais d'un mur/train de face.
            if (!face && state.Grace && state.SafeLaneAvailable)
            {
                d.Verdict = CollisionVerdict.EjectedGrace;
                d.NeedsEject = true;
                return d;
            }

            if (state.Hoverboard || state.Shield)
            {
                if (!state.SafeLaneAvailable)
                {
                    // Nulle part où éjecter : la protection ne peut pas
                    // faire traverser le train, capture.
                    d.Verdict = CollisionVerdict.FatalCapture;
                    d.CountsAsError = true;
                    return d;
                }
                d.Verdict = state.Hoverboard
                    ? CollisionVerdict.HoverAbsorbed
                    : CollisionVerdict.ShieldAbsorbed;
                d.ConsumeHoverboard = state.Hoverboard;
                d.ConsumeShield = !state.Hoverboard;
                d.NeedsEject = true;
                d.CountsAsError = true; // Givre revient proche
                return d;
            }

            if (face)
            {
                // Mur/train de face = capture directe (règle Mustapha),
                // même sans erreur préalable, même en grâce/sprint.
                d.Verdict = CollisionVerdict.FatalCapture;
                d.CountsAsError = true;
                return d;
            }

            // Flanc / coin / rampe prise de côté : trébuchement + éjection.
            if (!state.SafeLaneAvailable)
            {
                d.Verdict = CollisionVerdict.FatalCapture;
                d.CountsAsError = true;
                return d;
            }
            d.NeedsEject = true;
            if (state.Grace)
            {
                // Éjection sans 2e erreur : la grâce évite la chaîne,
                // mais ne laisse jamais le héros dans le train.
                d.Verdict = CollisionVerdict.EjectedGrace;
                return d;
            }
            d.Verdict = state.ErrorWindow
                ? CollisionVerdict.FatalCapture
                : CollisionVerdict.Stumbled;
            d.CountsAsError = true;
            return d;
        }

        /// <summary>
        /// Contact pendant un vol actif (mini-avion / jetpack /
        /// véhicule volant), décision pure appelée par
        /// PlayerController.RegisterHit quand IsJetFlying. En
        /// croisière les pieds sont au-dessus de tout (aucun
        /// recouvrement AABB) ; le contact ne peut arriver qu'au
        /// décollage (0,85 s) et à l'atterrissage (1,25 s), phases
        /// où le joueur ne peut ni sauter ni glisser. Le catalogue
        /// promet « vol au-dessus des obstacles » : jamais d'erreur,
        /// jamais de capture, jamais de charge consommée pendant
        /// tout le vol, fin comprise. Cassable/rampe : survolé
        /// (PassedGrace, rien détruit). Solide : éjection latérale
        /// si une voie sûre existe (EjectedGrace, jamais traversé) ;
        /// sans voie sûre, pas d'erreur non plus — le push-out
        /// géométrique de TrackManager sort le héros du volume et
        /// la montée/descente termine la sortie.
        /// </summary>
        public static CollisionDecision DecideFlying(ObstacleKind kind,
            bool safeLaneAvailable)
        {
            CollisionDecision d;
            d.CountsAsError = false;
            d.ConsumeShield = false;
            d.ConsumeHoverboard = false;
            if (IsSolid(kind))
            {
                d.Verdict = CollisionVerdict.EjectedGrace;
                d.NeedsEject = safeLaneAvailable;
            }
            else
            {
                d.Verdict = CollisionVerdict.PassedGrace;
                d.NeedsEject = false;
            }
            return d;
        }

        /// <summary>
        /// Volume porteur légitime (revue C2) : seuls la rampe suivie et
        /// le toit d'un train/wagon peuvent exempter un contact quand le
        /// héros court dessus. Un obstacle posé SUR le toit (OnRoof),
        /// un mur, un bonhomme ou une arche ne sont jamais des supports :
        /// ils restent actifs même héros sur le toit.
        /// </summary>
        public static bool IsSupportCarrier(ObstacleKind kind, bool onRoof)
        {
            return !onRoof &&
                   (kind == ObstacleKind.TrainRamp || IsLong(kind));
        }

        /// <summary>
        /// Push-out positionnel (revue C3) : x hors du volume solide,
        /// par le flanc le plus proche QUI RESTE SUR LA PISTE. Pour un
        /// train de voie de bord, le flanc extérieur tombe hors piste :
        /// clamper là laisserait le héros DANS le volume (ancien bug),
        /// on sort donc par le flanc intérieur. Le résultat est toujours
        /// à au moins PlayerHalfWidth + marge du centre du solide.
        /// </summary>
        public static float PushOutX(float playerX, float centerX,
            float halfWidth, float laneWidth)
        {
            float clearance = halfWidth + PlayerHalfWidth + 0.04f;
            float side = playerX >= centerX ? 1f : -1f;
            float target = centerX + side * clearance;
            if (Math.Abs(target) > laneWidth)
                target = centerX - side * clearance;
            float bound = laneWidth * 1.35f;
            if (target > bound) target = bound;
            if (target < -bound) target = -bound;
            return target;
        }

        /// <summary>
        /// Direction d'éjection autorisée (revue M1) : si le héros est
        /// déjà décalé d'un côté du solide (coin/flanc), éjecter de
        /// l'autre côté traverserait le volume ; seule la direction du
        /// décalage est permise. Centré : les deux côtés sont permis.
        /// </summary>
        public static bool EjectDirectionAllowed(float offsetFromObstacle,
            int direction)
        {
            if (offsetFromObstacle > 0.2f) return direction > 0;
            if (offsetFromObstacle < -0.2f) return direction < 0;
            return direction != 0;
        }

        /// <summary>
        /// Horizon de sécurité d'une voie d'éjection (revue M1) :
        /// horizon TEMPOREL de 0,8 s pour un solide en approche, en
        /// tenant compte de sa vitesse relative (train arrivant :
        /// ratio &gt; 1, le front se rapproche plus vite que le
        /// défilement). Un cassable n'a besoin que du recouvrement
        /// immédiat : la grâce post-choc couvre son arrivée proche.
        /// </summary>
        public static float EjectHorizon(float speed, float relativeRatio,
            bool solid)
        {
            if (!solid) return 0.45f;
            float ratio = relativeRatio < 1f ? 1f : relativeRatio;
            float horizon = speed * ratio * 0.8f;
            return horizon < 6.0f ? 6.0f : horizon;
        }

        /// <summary>
        /// Priorité d'arbitrage quand plusieurs contacts tombent la
        /// même frame (revue M3 : un seul résolu par frame, les autres
        /// différés sans perdre leur nature). Un front solide fatal ne
        /// doit jamais être masqué par un cassable de la même rangée.
        /// </summary>
        public static int ContactPriority(ObstacleKind kind,
            ContactKind contact)
        {
            if (IsSolid(kind))
                return contact == ContactKind.Front ? 40 : 30;
            if (kind == ObstacleKind.TrainRamp) return 20;
            return 10;
        }

        /// <summary>
        /// Re-ramassage de l'avion en vol (revue M5) : prolonge le vol
        /// sans réinitialiser la phase écoulée, sinon le facteur de
        /// décollage repart de 0 et l'avion plonge au sol d'un coup.
        /// Retourne le nouveau temps restant ; durationOut conserve
        /// elapsed = duration - remaining.
        /// </summary>
        public static float JetTimerRefresh(float elapsed, float remaining,
            float newDuration, out float durationOut)
        {
            float refreshed = remaining > newDuration
                ? remaining : newDuration;
            durationOut = (elapsed > 0f ? elapsed : 0f) + refreshed;
            return refreshed;
        }
    }

    /// <summary>Phases de poursuite (cahier V4 §5).</summary>
    public enum ChasePhase
    {
        Follow = 0,   // derrière, distancé (départ visible puis recul)
        Threaten = 1, // proche après une erreur : alerte HUD
        CatchUp = 2,  // il fond sur le héros juste après l'erreur
        Attack = 3,   // bond de capture (2e erreur / choc fatal)
        Capture = 4,  // capture en cours -> game over
        Recover = 5   // fenêtre de récupération : le joueur le distance
    }

    /// <summary>
    /// Règle « une erreur » (type Subway Surfers), pure et testable.
    /// Départ : Givre visible puis recule (Follow). 1re erreur non
    /// fatale : CatchUp -> Threaten (proche, HUD Danger), puis Recover
    /// pendant qu'on court proprement ; au bout de RecoverySeconds
    /// propres, erreur pardonnée (Follow). 2e erreur pendant la fenêtre
    /// ou choc fatal direct : Attack -> Capture.
    /// </summary>
    public class ChaseRule
    {
        public const float RecoverySeconds = 7.0f;
        public const float CatchUpSeconds = 0.55f;
        public const float ThreatenSeconds = 1.50f;
        public const float StartGap = 3.30f;   // visible au départ
        public const float CloseGap = 1.55f;   // proche après une erreur
        public const float SafeGap = 4.60f;    // distancé (hors cadre)
        public const float ForgiveGap = 3.60f; // reculé au-delà du cadre

        public ChasePhase Phase { get; private set; }
        public bool ErrorWindowActive { get; private set; }
        public bool Captured { get; private set; }
        public float CleanSeconds { get; private set; }
        public int ErrorsThisRun { get; private set; }

        /// <summary>Progression de récupération 0..1 (HUD/jauge).</summary>
        public float Recovery01
        {
            get
            {
                if (!ErrorWindowActive) return 1f;
                float t = CleanSeconds / RecoverySeconds;
                return t < 0f ? 0f : (t > 1f ? 1f : t);
            }
        }

        /// <summary>Distance cible de Givre selon la phase (m derrière).</summary>
        public float TargetGap
        {
            get
            {
                switch (Phase)
                {
                    case ChasePhase.CatchUp:
                    case ChasePhase.Threaten:
                        return CloseGap;
                    case ChasePhase.Recover:
                        // Recul régulier pendant la fenêtre propre :
                        // de CloseGap à ForgiveGap quand l'erreur est pardonnée.
                        return CloseGap + (ForgiveGap - CloseGap) * Recovery01;
                    case ChasePhase.Attack:
                    case ChasePhase.Capture:
                        return 0.85f;
                    default:
                        return SafeGap;
                }
            }
        }

        public ChaseRule() { BeginRun(); }

        public void BeginRun()
        {
            Phase = ChasePhase.Follow;
            ErrorWindowActive = false;
            Captured = false;
            CleanSeconds = 0f;
            ErrorsThisRun = 0;
        }

        /// <summary>Reprise après capture (Continue) : fenêtre refermée.</summary>
        public void Revive()
        {
            Phase = ChasePhase.Follow;
            ErrorWindowActive = false;
            Captured = false;
            CleanSeconds = 0f;
            ErrorsThisRun = 0;
        }

        /// <summary>
        /// Erreur absorbée par bouclier/hoverboard : compte comme erreur
        /// et (re)lance la fenêtre « Givre proche », mais ne capture
        /// JAMAIS — la protection a fait son travail. Sans ceci, un
        /// bouclier pendant la fenêtre passait en Attack sans game over
        /// (joueur fantôme invulnérable, revue collisions C1).
        /// </summary>
        public void RegisterAbsorbedError()
        {
            if (Captured) return;
            ErrorsThisRun++;
            ErrorWindowActive = true;
            CleanSeconds = 0f;
            Phase = ChasePhase.CatchUp;
        }

        /// <summary>
        /// Erreur non fatale comptée. Retourne true si c'est la 2e erreur
        /// pendant la fenêtre : capture immédiate.
        /// </summary>
        public bool RegisterError()
        {
            if (Captured) return true;
            ErrorsThisRun++;
            if (ErrorWindowActive)
            {
                Phase = ChasePhase.Attack;
                Captured = true;
                return true;
            }
            ErrorWindowActive = true;
            CleanSeconds = 0f;
            Phase = ChasePhase.CatchUp;
            return false;
        }

        /// <summary>Choc fatal direct (mur/train de face) : capture.</summary>
        public void RegisterFatal()
        {
            if (Captured) return; // jamais de double comptage post-capture
            ErrorsThisRun++;
            Phase = ChasePhase.Attack;
            Captured = true;
        }

        /// <summary>Capture en cours (après le bond d'Attack).</summary>
        public void BeginCapture()
        {
            if (Captured) Phase = ChasePhase.Capture;
        }

        /// <summary>
        /// Règle Mustapha : 7 s propres, sans accélération. Les bonus /
        /// frôlements ne raccourcissent plus la fenêtre (revue M6) ;
        /// l'API reste pour les appelants, sans effet sur le temps.
        /// </summary>
        public void BoostRecovery(float seconds)
        {
            // Volontairement sans effet : récupération = 7 s propres.
        }

        /// <summary>
        /// Avance le temps propre. Retourne true à la frame où l'erreur
        /// est pardonnée (Givre distancé, phase Follow).
        /// </summary>
        public bool Tick(float dt)
        {
            if (Captured || !ErrorWindowActive || dt <= 0f) return false;
            CleanSeconds += dt;
            if (CleanSeconds >= RecoverySeconds)
            {
                ErrorWindowActive = false;
                CleanSeconds = 0f;
                Phase = ChasePhase.Follow;
                return true;
            }
            if (CleanSeconds < CatchUpSeconds) Phase = ChasePhase.CatchUp;
            else if (CleanSeconds < ThreatenSeconds) Phase = ChasePhase.Threaten;
            else Phase = ChasePhase.Recover;
            return false;
        }
    }
}
