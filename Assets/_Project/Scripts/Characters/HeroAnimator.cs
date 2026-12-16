using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// États d'animation. Les 7 premières valeurs sont historiques (ne pas
    /// réordonner) ; FastRun..Present sont les ajouts refonte FROST RUN.
    /// </summary>
    public enum HeroAnimState
    {
        Idle, Run, Jump, Slide, Stumble, Crash, Celebrate,
        FastRun, Land, Roll, Fear, Collect, Victory, Captured, Present,
        HoverRide, JetFly
    }

    /// <summary>
    /// Expression faciale pilotable (sourcils, bouche, yeux, joues).
    /// Auto = déduite de l'état d'animation (comportement historique).
    /// SetExpression(expr, durée) force une expression puis revient à Auto.
    /// </summary>
    public enum HeroExpression
    {
        Auto, Neutral, Smile, Joy, Fear, Determined, Hurt
    }

    /// <summary>
    /// Animation 100 % procédurale sur la hiérarchie nommée de HeroFactory.
    /// Aucun Animator Controller, aucune allocation par frame (structs,
    /// MaterialPropertyBlock et EmitParams réutilisés, listes préallouées).
    /// Convention : héros face +Z ; rotation X négative = membre vers l'avant,
    /// rotation X positive des hanches = buste penché en avant.
    ///
    /// Niveau cartoon premium :
    ///  - anticipation / squash &amp; stretch élastique (ressort sous-amorti,
    ///    volume conservé, torse + jupe + ceinture + tête atténuée) ;
    ///  - follow-through par ressorts indépendants : écharpe, barbe, bonnet,
    ///    pompon (position + écrasement), hotte — retards différents, impulsions
    ///    sur saut/atterrissage/glissade/crash/changement de voie ;
    ///  - esquive penchée AUTOMATIQUE : la vitesse latérale réelle de la racine
    ///    (PlayerController déplace x) incline hanches/épaules, tête en
    ///    contre-inclinaison, accessoires qui balancent — aucun branchement
    ///    requis, PlayLaneChange(int) ajoute l'impulsion + le puff de neige ;
    ///  - pose de saut pilotée par la vélocité verticale réelle (montée étirée,
    ///    descente écartée, préparation de réception près du sol) ;
    ///  - ombre de contact douce plaquée au sol : rétrécit/s'éclaircit avec la
    ///    hauteur de saut, s'étale en glissade/crash, se resserre à l'appui ;
    ///  - 5.0 anti-robot : blend différencié par articulation (extrémités
    ///    en retard), harmonique de foulée, rebond cos^2 sans cusp, queues
    ///    d'écharpe en fouet contre-phase, sac qui rebondit déphasé, idle
    ///    avec tap du pied, ciseaux aériens en descente de saut ;
    ///  - effets : neige soulevée (course, glissade, atterrissage, trébuchement,
    ///    crash), étincelles dorées de collecte, anneau/flash de bouclier,
    ///    étoiles de crash, clignement + regard qui vit (idle/menu).
    ///
    /// HOOKS PUBLICS pour le coordinateur (tous optionnels, le reste est auto) :
    ///  - PlayCollectBurst() / PlayCollectBurst(Vector3 worldPos) : collecte.
    ///  - PlayShieldPulse() : activation du bouclier ; SetShieldActive(bool) :
    ///    anneau persistant pendant le bouclier ; PlayShieldBreak() : rupture.
    ///  - PlayLaneChange(int direction) : -1 gauche / +1 droite (impulsion).
    ///  - PlayLandBurst(float strength) : atterrissage forcé (rampe, chute).
    /// Les nœuds optionnels (Beard/Hat/Pompon/Hotte) sont ignorés s'ils
    /// n'existent pas chez le héros courant (Zia/Kai/Amira).
    /// </summary>
    public class HeroAnimator : MonoBehaviour
    {
        public HeroAnimState State { get; private set; }
        public float SpeedFactor { get; private set; }
        /// <summary>Personnage courant (profil de démarche + poses signatures).</summary>
        public CharacterId Character { get; private set; }
        /// <summary>Expression forcée courante (Auto = pilotée par l'état).</summary>
        public HeroExpression Expression { get; private set; }

        private CharacterAnimProfile _profile;
        private bool _signature;          // pose signature en cours (victoire/présentation)
        private float _transientDuration; // durée des états temporaires (Land/Roll/Fear/Collect)

        private Transform _hips, _head, _armL, _armR, _forearmL, _forearmR;
        private Transform _legL, _legR, _shinL, _shinR, _accessory;
        private Transform _beard, _hat, _pompon, _hotte;
        private Transform _hairTail, _backpack, _browL, _browR, _mouth;
        private Transform _scarfTailA, _scarfTailB; // queues d'écharpe (fouet secondaire)
        private Transform _mouthFear, _mouthJoy, _mouthHurt;
        private readonly List<Transform> _mouthBaseParts = new List<Transform>();
        private readonly List<Transform> _cheeks = new List<Transform>();
        private readonly List<Vector3> _cheekBaseScales = new List<Vector3>();
        private float _expressionTimer;      // > 0 : retour Auto à échéance
        private float _eyeExpressionScale = 1f;
        private int _mouthVariant = -1;      // 0 base, 1 peur, 2 joie
        private bool _accessoryIsScarf;
        private Vector3 _browLBasePos, _browRBasePos, _mouthBaseScale = Vector3.one;
        private Quaternion _browLBaseRot = Quaternion.identity, _browRBaseRot = Quaternion.identity;
        private Transform _stars, _shadow, _shieldRing, _flash;
        private Renderer _shadowRenderer, _ringRenderer, _flashRenderer;
        private Vector3 _hipsBasePos, _headBasePos, _shadowBaseScale;
        private Vector3 _headBaseScale = Vector3.one;
        private Vector3 _pomponBasePos, _hotteBasePos;
        private Quaternion _accessoryBaseRot = Quaternion.identity;
        private Quaternion _beardBaseRot = Quaternion.identity;
        private Quaternion _hatBaseRot = Quaternion.identity;
        private Quaternion _hotteBaseRot = Quaternion.identity;
        private Quaternion _hairBaseRot = Quaternion.identity;
        private Quaternion _backpackBaseRot = Quaternion.identity;
        private Quaternion _scarfTailABaseRot = Quaternion.identity;
        private Quaternion _scarfTailBBaseRot = Quaternion.identity;
        private Vector3 _backpackBasePos;
        private bool _refsReady;

        // Pièces écrasées par le squash (torse, jupe, ceinture, bassin).
        private readonly List<Transform> _squashParts = new List<Transform>();
        private readonly List<Vector3> _squashBaseScales = new List<Vector3>();
        private readonly List<float> _squashWeights = new List<float>();

        // Yeux : clignement (échelle Y) + regard (iris/pupille/reflets décalés).
        private readonly List<Transform> _eyes = new List<Transform>();
        private readonly List<Vector3> _eyeBaseScales = new List<Vector3>();
        private readonly List<Transform> _lookParts = new List<Transform>();
        private readonly List<Vector3> _lookBasePos = new List<Vector3>();
        private float _blinkTimer = 2.2f;
        private float _blinkPhase = -1f; // < 0 : pas de clignement en cours
        private float _lookTimer;
        private Vector2 _lookTarget, _lookCurrent;

        private HeroAnimState _returnState = HeroAnimState.Idle;
        private float _stateTime;
        private float _runPhase;
        private float _globalTime;
        private float _landSquash; // impulsion de réception (1 -> 0)
        private float _celebrateFxTimer;

        // Mouvement réel de la racine (saut + voies, pilotés par PlayerController).
        private Vector3 _prevRootPos;
        private bool _hasPrevRootPos;
        private float _groundY;
        private float _rootVelY;      // lissée
        private float _lateralVel;    // lissée
        private float _lean, _leanVelocity; // inclinaison d'esquive (degrés Z hanches)

        // Ressorts de follow-through (angle Euler + vitesse angulaire).
        private struct Spring
        {
            public Vector3 Angle;
            public Vector3 Velocity;
        }

        private Spring _scarfSpring, _beardSpring, _hatSpring, _hotteSpring;
        private Spring _hairSpring, _backpackSpring;
        private Spring _scarfTailASpring, _scarfTailBSpring;
        private Vector3 _pomponOffset, _pomponVelocity;
        private float _squash = 1f, _squashVelocity;

        // Effets (construits une fois, émis par bursts, zéro allocation/frame).
        private ParticleSystem _snow, _sparkles;
        private ParticleSystem.EmitParams _emit;
        private float _snowRate = -1f;
        private float _ringTimer = -1f;   // >= 0 : pulse d'anneau en cours
        private float _ringDuration = 0.55f;
        private bool _shieldActive;
        private float _ringSpin;
        private float _flashTimer = -1f;
        private Color _flashColor = Color.white;
        // Initialisé paresseusement dans EnsureRefs : le constructeur
        // MaterialPropertyBlock est interdit en initialiseur de champ
        // MonoBehaviour (exception à l'AddComponent en edit mode).
        private MaterialPropertyBlock _block;

        // Véhicule actif détecté (correctif super-pouvoirs) : les
        // visuels ride sont frères du modèle sous Player, construits
        // paresseusement par PlayerController/VehicleVisuals et
        // activés/désactivés par lui. L'animateur les repère par nom
        // pour choisir la pose EXACTE du véhicule (avant : une seule
        // pose HoverRide pour hoverboard/trottinette/skate/moto et
        // une seule JetFly pour avion/drone/jetpack — pieds et mains
        // ne touchaient rien, héros en l'air au-dessus ou à travers
        // l'équipement) et pour suivre son bob/roll réels : les
        // hanches compensent le déplacement vertical du véhicule,
        // donc le contact pied/deck et main/guidon ne s'ouvre jamais.
        private enum VehicleKind
        {
            None, Hoverboard, Scooter, Skate, Moto,
            JetPlane, FlyingVehicle, Jetpack
        }

        private VehicleKind _vehicle = VehicleKind.None;
        private float _vehicleDeltaY;   // bob réel du véhicule ce frame
        private float _vehicleRollZ;    // roll réel (degrés, borné)
        private float _vehiclePitchX;   // pitch réel (degrés, borné)
        private readonly Transform[] _vehicleNodes = new Transform[7];
        private float _vehicleSearchTimer;
        private bool _backpackHiddenForJetpack;
        private static readonly string[] VehicleNodeNames =
        {
            "Hoverboard", "ScooterRide", "SkateRide", "MotoRide",
            "JetpackPlane", "FlyingVehicleRide", "JetpackRide"
        };
        private static readonly float[] VehicleBaseY =
            { -0.16f, -0.30f, -0.24f, -0.42f, -0.18f, -0.30f, 1.02f };

        private struct Pose
        {
            public float HipsY, HipsX;
            public float Squash; // 1 neutre, < 1 écrasé, > 1 étiré
            public Vector3 Hips, Head, ArmL, ArmR, ForearmL, ForearmR, LegL, LegR, ShinL, ShinR;
            public Vector3 Accessory, Beard, Hat, Hotte, HairTail, Backpack;
        }

        private void Awake()
        {
            SpeedFactor = 1f;
            State = HeroAnimState.Idle;
            Character = CharacterId.Niko;
            _profile = CharacterCatalog.Get(Character).Anim;
            EnsureRefs();
        }

        /// <summary>
        /// Bascule le profil de démarche et les poses signatures sur un
        /// personnage. Appelé par HeroFactory à la création ; peut aussi
        /// être appelé par l'UI si un même modèle change de personnage.
        /// </summary>
        public void SetCharacter(CharacterId character)
        {
            Character = character;
            _profile = CharacterCatalog.Get(character).Anim;
        }

        private void OnEnable()
        {
            if (_shadow != null) _shadow.gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            if (_shadow != null) _shadow.gameObject.SetActive(false);
            if (_shieldRing != null) _shieldRing.gameObject.SetActive(false);
            if (_flash != null) _flash.gameObject.SetActive(false);
            if (_snow != null) _snow.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            _snowRate = -1f;
        }

        // ---------- API publique historique (signatures inchangées) ----------
        public void PlayIdle() { SetState(HeroAnimState.Idle); }
        public void PlayRun() { SetState(HeroAnimState.Run); }
        public void PlayJump() { SetState(HeroAnimState.Jump); }
        public void PlaySlide() { SetState(HeroAnimState.Slide); }
        public void PlayCrash() { SetState(HeroAnimState.Crash); }
        public void PlayCelebrate() { _signature = false; SetState(HeroAnimState.Celebrate); }

        /// <summary>Trébuche 0,65 s puis revient à l'état précédent (course ou idle).</summary>
        public void PlayStumble()
        {
            if (State != HeroAnimState.Stumble) _returnState = State == HeroAnimState.Run ? HeroAnimState.Run : HeroAnimState.Idle;
            SetState(HeroAnimState.Stumble);
        }

        /// <summary>0 (pause figée) à 2 (sprint) : fréquence et amplitude de course.</summary>
        public void SetSpeedFactor(float factor)
        {
            SpeedFactor = Mathf.Clamp(factor, 0f, 2f);
        }

        /// <summary>
        /// Force une expression faciale (sourcils + bouche + yeux + joues),
        /// indépendamment de l'état d'animation. duration &gt; 0 : retour
        /// automatique à Auto après ce délai ; duration = 0 : jusqu'au
        /// prochain SetExpression(HeroExpression.Auto). Exemples :
        /// SetExpression(HeroExpression.Fear, 0.8f) au frôlement d'obstacle,
        /// SetExpression(HeroExpression.Joy, 1.2f) à la collecte d'un bonus.
        /// </summary>
        public void SetExpression(HeroExpression expression, float duration = 0f)
        {
            EnsureRefs();
            Expression = expression;
            _expressionTimer = expression == HeroExpression.Auto
                ? 0f : Mathf.Max(0f, duration);
        }

        /// <summary>Revient à l'expression automatique pilotée par l'état.</summary>
        public void ClearExpression() { SetExpression(HeroExpression.Auto); }

        // ---------- nouveaux états refonte FROST RUN ----------

        /// <summary>Course rapide : buste penché, foulée ample, bras en piston.</summary>
        public void PlayFastRun() { SetState(HeroAnimState.FastRun); }
        /// <summary>Pose hoverboard : pieds écartés, bras d'équilibre, buste penché.</summary>
        public void PlayHoverRide() { SetState(HeroAnimState.HoverRide); }
        /// <summary>Pose mini-avion : bras en ailes, jambes tendues, regard horizon.</summary>
        public void PlayJetFly() { SetState(HeroAnimState.JetFly); }

        /// <summary>
        /// Atterrissage : écrasement + neige, puis retour automatique à la
        /// course (ou idle). strength ~0,5 (petit saut) à 1,5 (chute/rampe).
        /// </summary>
        public void PlayLand(float strength = 1f)
        {
            _returnState = State == HeroAnimState.Run || State == HeroAnimState.FastRun
                ? HeroAnimState.Run : HeroAnimState.Idle;
            _transientDuration = 0.30f;
            SetState(HeroAnimState.Land);
            PlayLandBurst(strength);
        }

        /// <summary>Roulade avant complète (0,55 s) puis retour course/idle.</summary>
        public void PlayRoll()
        {
            _returnState = State == HeroAnimState.Run || State == HeroAnimState.FastRun
                ? HeroAnimState.Run : HeroAnimState.Idle;
            _transientDuration = 0.55f;
            SetState(HeroAnimState.Roll);
        }

        /// <summary>
        /// Peur : tremblement, bras levés, yeux écarquillés, regard vers le
        /// poursuivant. À déclencher quand le poursuivant se rapproche ou
        /// après un frôlement. Retour automatique après duration.
        /// </summary>
        public void PlayFear(float duration = 0.85f)
        {
            if (State == HeroAnimState.Crash || State == HeroAnimState.Captured) return;
            _returnState = State == HeroAnimState.Run || State == HeroAnimState.FastRun
                ? HeroAnimState.Run : HeroAnimState.Idle;
            _transientDuration = Mathf.Clamp(duration, 0.2f, 3f);
            SetState(HeroAnimState.Fear);
        }

        /// <summary>
        /// Collecte : petit saut de joie bras levés + étincelles, retour
        /// automatique. Différent de PlayCollectBurst (effet seul, sans pose).
        /// </summary>
        public void PlayCollect()
        {
            if (State == HeroAnimState.Crash || State == HeroAnimState.Captured) return;
            _returnState = State == HeroAnimState.Run || State == HeroAnimState.FastRun
                ? HeroAnimState.Run : HeroAnimState.Idle;
            _transientDuration = 0.45f;
            SetState(HeroAnimState.Collect);
            PlayCollectBurst();
        }

        /// <summary>Victoire : pose signature du personnage en boucle.</summary>
        public void PlayVictory()
        {
            _signature = true;
            SetState(HeroAnimState.Victory);
        }

        /// <summary>
        /// Animation signature du personnage (sélection/victoire) :
        /// Niko petit saut de victoire, Zia danse acrobatique, Kai observe
        /// les environs jumelles en main, Amira pose de championne,
        /// Santa rire ventre qui tremble.
        /// </summary>
        public void PlaySignature()
        {
            _signature = true;
            SetState(HeroAnimState.Victory);
        }

        /// <summary>
        /// Capture par le poursuivant : mains en l'air, tremblement,
        /// regard en arrière, puis affaissement. État terminal (comme Crash)
        /// jusqu'au prochain PlayIdle/PlayRun.
        /// </summary>
        public void PlayCaptured() { SetState(HeroAnimState.Captured); }

        /// <summary>
        /// Présentation sélection : pose signature TENUE, pieds au sol,
        /// respiration lente, accessoires quasi au repos. La rotation
        /// 360° appartient au parent (UiDragRotate / HeroPreviewRig) :
        /// l'animateur ne réécrit plus le yaw racine, sinon drag +
        /// auto-rotation + oscillation ±28° se composaient et le héros
        /// sautait/écrasait (pose Celebrate) pendant l'inspection —
        /// barbe, chapeaux, sacs et queues semblaient se détacher.
        /// PlayIdle() arrête la présentation.
        /// </summary>
        public void PlayPresent()
        {
            _signature = true;
            SetState(HeroAnimState.Present);
        }

        // ---------- hooks d'effets (nouveaux, optionnels) ----------

        /// <summary>Étincelles dorées + flash au torse (collecte cadeau/étoile).</summary>
        public void PlayCollectBurst()
        {
            PlayCollectBurst(transform.TransformPoint(new Vector3(0f, 1.05f, 0.05f)));
        }

        /// <summary>Idem, à la position monde de l'objet collecté.</summary>
        public void PlayCollectBurst(Vector3 worldPos)
        {
            EnsureRefs();
            EmitSparkles(worldPos, 18, new Color(1.9f, 1.35f, 0.40f, 1f));
            StartFlash(new Color(1f, 0.78f, 0.30f, 0.80f));
            _squashVelocity += 1.1f; // petit pop de joie
        }

        /// <summary>Anneau cyan qui s'étend + étincelles : activation du bouclier.</summary>
        public void PlayShieldPulse()
        {
            EnsureRefs();
            _ringTimer = 0f;
            _ringDuration = 0.55f;
            if (_shieldRing != null) _shieldRing.gameObject.SetActive(true);
            EmitSparkles(transform.TransformPoint(new Vector3(0f, 0.95f, 0f)), 16,
                new Color(0.45f, 1.35f, 1.9f, 1f));
            StartFlash(new Color(0.35f, 0.85f, 1f, 0.65f));
        }

        /// <summary>Anneau persistant discret pendant que le bouclier est actif.</summary>
        public void SetShieldActive(bool active)
        {
            EnsureRefs();
            _shieldActive = active;
            if (_shieldRing != null && active) _shieldRing.gameObject.SetActive(true);
        }

        /// <summary>Rupture du bouclier : anneau rapide, éclats cyan, secousse accessoires.</summary>
        public void PlayShieldBreak()
        {
            EnsureRefs();
            _shieldActive = false;
            _ringTimer = 0f;
            _ringDuration = 0.38f;
            if (_shieldRing != null) _shieldRing.gameObject.SetActive(true);
            EmitSparkles(transform.TransformPoint(new Vector3(0f, 1.0f, 0f)), 28,
                new Color(0.55f, 1.45f, 2.0f, 1f));
            StartFlash(new Color(0.45f, 0.90f, 1f, 0.85f));
            KickSprings(26f);
        }

        /// <summary>
        /// Impulsion d'esquive sur changement de voie (-1 gauche, +1 droite) :
        /// lean + balancement des accessoires + puff de neige latéral.
        /// L'inclinaison de base est déjà automatique (vitesse latérale réelle).
        /// </summary>
        public void PlayLaneChange(int direction)
        {
            EnsureRefs();
            if (direction == 0) return;
            _leanVelocity -= direction * 95f;
            _scarfSpring.Velocity.z += direction * 60f;
            _hotteSpring.Velocity.z += direction * 42f;
            _beardSpring.Velocity.z += direction * 34f;
            _hatSpring.Velocity.z -= direction * 26f;
            _hairSpring.Velocity.z += direction * 58f;
            _backpackSpring.Velocity.z += direction * 40f;
            Vector3 feet = transform.position + new Vector3(0f, 0.08f, -0.10f);
            EmitSnow(feet, 10, new Vector3(-direction * 1.6f, 0.8f, -1.2f));
        }

        /// <summary>Atterrissage forcé : neige + écrasement (strength ~0,5 à 1,5).</summary>
        public void PlayLandBurst(float strength)
        {
            EnsureRefs();
            strength = Mathf.Clamp(strength, 0.2f, 2f);
            _landSquash = Mathf.Max(_landSquash, Mathf.Min(1f, strength));
            EmitSnow(GroundPoint(), Mathf.RoundToInt(24f * strength),
                new Vector3(0f, 0.6f, -1.4f));
            KickSprings(14f * strength);
        }

        /// <summary>
        /// Hauteur monde du sol sous le héros (défaut : hauteur à la création,
        /// 0 en partie). À appeler si le menu pose le héros sur un podium.
        /// </summary>
        public void SetGroundHeight(float worldY)
        {
            EnsureRefs();
            _groundY = worldY;
        }

        private void SetState(HeroAnimState state)
        {
            EnsureRefs();
            // Appels répétés du même état continu : ne pas relancer le cycle.
            if (state == State && (state == HeroAnimState.Run || state == HeroAnimState.Idle
                || state == HeroAnimState.Celebrate || state == HeroAnimState.Crash
                || state == HeroAnimState.FastRun || state == HeroAnimState.Victory
                || state == HeroAnimState.Present || state == HeroAnimState.Captured
                || state == HeroAnimState.HoverRide || state == HeroAnimState.JetFly))
                return;
            HeroAnimState previous = State;
            State = state;
            _stateTime = 0f;
            // Présentation : racine neutre (le parent porte le yaw 360°)
            // et ressorts remis à zéro — aucun retard hérité de la course
            // ne doit faire flotter barbe/chapeau/sac à l'ouverture.
            if (previous == HeroAnimState.Present || state == HeroAnimState.Present)
                transform.localRotation = Quaternion.identity;
            if (state == HeroAnimState.Present)
                ResetFollowThrough();
            if (_stars != null)
                _stars.gameObject.SetActive(state == HeroAnimState.Crash
                    || state == HeroAnimState.Captured);

            // Réceptions et impacts : écrasement + neige + secousse accessoires.
            if (previous == HeroAnimState.Jump && (state == HeroAnimState.Run || state == HeroAnimState.Idle))
            {
                _landSquash = 1f;
                EmitSnow(GroundPoint(), 26, new Vector3(0f, 0.6f, -1.6f));
                KickSprings(16f);
            }
            else if (previous == HeroAnimState.Jump && state == HeroAnimState.Slide)
            {
                _landSquash = 0.7f;
            }
            else if (previous == HeroAnimState.Slide && state == HeroAnimState.Run)
            {
                _landSquash = 0.55f;
                EmitSnow(GroundPoint(), 12, new Vector3(0f, 0.5f, -1.2f));
            }

            switch (state)
            {
                case HeroAnimState.Jump:
                    EmitSnow(GroundPoint(), 14, new Vector3(0f, 0.4f, -1.8f));
                    _scarfSpring.Velocity.x += 70f;
                    _beardSpring.Velocity.x += 55f;
                    _hatSpring.Velocity.x -= 60f;
                    _hotteSpring.Velocity.x -= 40f;
                    _hairSpring.Velocity.x += 64f;
                    _backpackSpring.Velocity.x -= 36f;
                    _scarfTailASpring.Velocity.x -= 80f;
                    _scarfTailBSpring.Velocity.x -= 62f;
                    _squashVelocity += 1.6f; // étirement élastique au décollage
                    break;
                case HeroAnimState.Slide:
                    EmitSnow(GroundPoint() + new Vector3(0f, 0f, 0.30f), 18,
                        new Vector3(0f, 0.7f, 1.6f));
                    KickSprings(12f);
                    break;
                case HeroAnimState.Stumble:
                    EmitSnow(GroundPoint(), 12, new Vector3(0f, 0.8f, -0.8f));
                    KickSprings(34f);
                    break;
                case HeroAnimState.Crash:
                    EmitSnow(GroundPoint() + new Vector3(0f, 0f, 0.25f), 44,
                        new Vector3(0f, 1.0f, 1.2f));
                    EmitSparkles(transform.TransformPoint(new Vector3(0f, 1.35f, 0f)), 12,
                        new Color(1.9f, 1.5f, 0.55f, 1f));
                    KickSprings(48f);
                    break;
                case HeroAnimState.Celebrate:
                case HeroAnimState.Victory:
                    _celebrateFxTimer = 0.24f;
                    EmitSparkles(transform.TransformPoint(new Vector3(0f, 1.45f, 0f)), 16,
                        new Color(1.9f, 1.35f, 0.40f, 1f));
                    break;
                case HeroAnimState.Roll:
                    EmitSnow(GroundPoint(), 16, new Vector3(0f, 0.6f, -1.4f));
                    KickSprings(20f);
                    break;
                case HeroAnimState.Fear:
                    KickSprings(18f);
                    break;
                case HeroAnimState.Captured:
                    EmitSnow(GroundPoint() + new Vector3(0f, 0f, 0.20f), 30,
                        new Vector3(0f, 0.9f, 1.0f));
                    KickSprings(40f);
                    break;
                case HeroAnimState.Collect:
                    _squashVelocity += 1.4f;
                    break;
            }
            UpdateSnowEmitter();
        }

        // ---------- boucle ----------
        private void Update()
        {
            Simulate(Time.deltaTime);
        }

        /// <summary>
        /// Avance l'animation d'un pas fixe dt (secondes). Utilisé par le
        /// showcase personnages (Editor/CharacterShowcase) pour poser les
        /// héros hors Play Mode ; en jeu, Update appelle Simulate chaque frame.
        /// </summary>
        public void Simulate(float dt)
        {
            if (!_refsReady) { EnsureRefs(); if (!_refsReady) return; }
            if (dt <= 0f) return;
            float springDt = Mathf.Min(dt, 1f / 30f); // stabilité des ressorts
            _stateTime += dt;
            _globalTime += dt;
            if (_expressionTimer > 0f)
            {
                _expressionTimer -= dt;
                if (_expressionTimer <= 0f) Expression = HeroExpression.Auto;
            }
            _landSquash *= Mathf.Exp(-dt * 6.5f);
            if (_landSquash < 0.01f) _landSquash = 0f;

            TrackRootMotion(dt);
            RefreshVehicle(dt);

            if (State == HeroAnimState.Stumble && _stateTime > 0.65f)
                SetState(_returnState);
            else if ((State == HeroAnimState.Land || State == HeroAnimState.Roll
                || State == HeroAnimState.Fear || State == HeroAnimState.Collect)
                && _stateTime > _transientDuration)
                SetState(_returnState);
            if (State == HeroAnimState.Run || State == HeroAnimState.FastRun
                || State == HeroAnimState.Fear || State == HeroAnimState.Collect)
            {
                float freq = _profile.RunFrequency > 0.1f ? _profile.RunFrequency : 9.2f;
                if (State == HeroAnimState.FastRun) freq *= 1.28f;
                _runPhase += dt * freq * Mathf.Max(SpeedFactor, 0.35f);
            }
            // Present : aucun yaw racine ici (voir PlayPresent). Le
            // parent (sélection / HeroPreviewRig) est seul maître du
            // 360°, drag et auto-rotation restent prévisibles.

            Pose pose = ComputePose();
            ApplyLean(ref pose, springDt);

            float blendSpeed = State == HeroAnimState.Run || State == HeroAnimState.Slide
                || State == HeroAnimState.Crash || State == HeroAnimState.FastRun
                || State == HeroAnimState.Roll || State == HeroAnimState.Land
                || State == HeroAnimState.Captured ? 17f : 11f;
            float k = 1f - Mathf.Exp(-dt * blendSpeed);
            // 5.0 anti-robot : chaque articulation a sa propre vitesse de
            // suivi. Hanches/jambes mènent, tête/avant-bras/tibias traînent
            // légèrement (fouet d'extrémité) au lieu d'un blend synchrone
            // unique qui rendait les transitions mécaniques.
            float kHips = 1f - Mathf.Exp(-dt * blendSpeed * 1.12f);
            float kHead = 1f - Mathf.Exp(-dt * blendSpeed * 0.82f);
            float kArm = 1f - Mathf.Exp(-dt * blendSpeed * 0.95f);
            float kFore = 1f - Mathf.Exp(-dt * blendSpeed * 0.76f);
            float kLeg = 1f - Mathf.Exp(-dt * blendSpeed * 1.05f);
            float kShin = 1f - Mathf.Exp(-dt * blendSpeed * 0.84f);

            Vector3 hipsPos = _hipsBasePos;
            hipsPos.x += pose.HipsX;
            hipsPos.y = pose.HipsY;
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, hipsPos, kHips);
            Apply(_hips, pose.Hips, kHips);
            Apply(_head, pose.Head, kHead);
            Apply(_armL, pose.ArmL, kArm);
            Apply(_armR, pose.ArmR, kArm);
            Apply(_forearmL, pose.ForearmL, kFore);
            Apply(_forearmR, pose.ForearmR, kFore);
            Apply(_legL, pose.LegL, kLeg);
            Apply(_legR, pose.LegR, kLeg);
            Apply(_shinL, pose.ShinL, kShin);
            Apply(_shinR, pose.ShinR, kShin);

            // Tête en retard sur le rebond (lag cartoon), sans décaler le cou.
            if (_head != null)
            {
                float headLag = 0f;
                if (State == HeroAnimState.Run || State == HeroAnimState.FastRun)
                    headLag = Mathf.Sin(_runPhase * 2f - 0.8f) * 0.008f;
                else if (State == HeroAnimState.Celebrate || State == HeroAnimState.Victory)
                    headLag = Mathf.Sin(_stateTime * 13f - 0.8f) * 0.005f;
                Vector3 hp = _headBasePos;
                hp.y += headLag;
                _head.localPosition = Vector3.Lerp(_head.localPosition, hp, k);
            }

            // Follow-through : chaque accessoire poursuit sa cible avec son
            // propre retard (écharpe souple, barbe lourde, bonnet vif, hotte massive).
            // Écharpe = grand débattement ; accessoire porté (jumelles,
            // casque, sacoche) = balancement atténué pour rester solidaire.
            // Plafonds d'attachement par pièce : avant, tout ressort
            // pouvait atteindre 70° (barbe mesurée ~34° en saut, chapeau
            // ~24° en crash par simulation du ressort) — le haut de la
            // barbe quittait les joues, le bord du chapeau le crâne, le
            // sac ses bretelles statiques. Chaque plafond garde le
            // follow-through visible sans ouvrir de jour à l'ancre.
            // Écharpe/cheveux/queues gardent un plafond large : leurs
            // racines sont désormais pivotées à l'ancre (HeroFactory),
            // l'envol en course ne les détache plus.
            Vector3 accessoryTarget = _accessoryIsScarf ? pose.Accessory : pose.Accessory * 0.35f;
            ApplySpring(_accessory, _accessoryBaseRot, ref _scarfSpring, accessoryTarget,
                55f, 9f, springDt, _accessoryIsScarf ? 26f : 8f);
            ApplySpring(_beard, _beardBaseRot, ref _beardSpring, pose.Beard, 70f, 11f, springDt, 11f);
            ApplySpring(_hat, _hatBaseRot, ref _hatSpring, pose.Hat, 95f, 12f, springDt, 8f);
            ApplySpring(_hotte, _hotteBaseRot, ref _hotteSpring, pose.Hotte, 42f, 8.5f, springDt, 8f);
            ApplySpring(_hairTail, _hairBaseRot, ref _hairSpring, pose.HairTail, 48f, 8f, springDt, 28f);
            ApplySpring(_backpack, _backpackBaseRot, ref _backpackSpring, pose.Backpack, 44f, 8.5f, springDt, 8f);
            // Queues d'écharpe : fouet en contre-phase de l'écharpe mère,
            // raideurs différentes (A souple, B plus vive) — jamais rigides.
            Vector3 tailTargetA = new Vector3(-_scarfSpring.Angle.x * 0.42f,
                _scarfSpring.Angle.y * 0.5f, -_scarfSpring.Angle.z * 0.55f);
            Vector3 tailTargetB = new Vector3(-_scarfSpring.Angle.x * 0.34f,
                -_scarfSpring.Angle.y * 0.45f, -_scarfSpring.Angle.z * 0.46f);
            ApplySpring(_scarfTailA, _scarfTailABaseRot, ref _scarfTailASpring, tailTargetA, 38f, 7f, springDt, 24f);
            ApplySpring(_scarfTailB, _scarfTailBBaseRot, ref _scarfTailBSpring, tailTargetB, 52f, 8f, springDt, 24f);
            if (_backpack != null)
            {
                // Rebond vertical du sac, déphasé après les hanches/hotte.
                float packBob = 0f;
                if (State == HeroAnimState.Run || State == HeroAnimState.FastRun)
                    packBob = Mathf.Sin(_runPhase * 2f - 1.15f) * 0.006f * SpeedFactor;
                else if (State == HeroAnimState.Celebrate || State == HeroAnimState.Victory)
                    packBob = Mathf.Sin(_stateTime * 13f - 1.1f) * 0.005f;
                Vector3 bp = _backpackBasePos;
                bp.y += packBob;
                _backpack.localPosition = Vector3.Lerp(_backpack.localPosition, bp, k);
            }
            if (_pompon != null)
            {
                // Le pompon est au bout du bonnet : il traîne en position et
                // s'écrase légèrement quand il rattrape son retard.
                Vector3 target = new Vector3(
                    -_hatSpring.Angle.z * 0.0016f,
                    -Mathf.Abs(_hatSpring.Angle.x) * 0.0012f,
                    -_hatSpring.Angle.x * 0.0022f);
                Vector3 accel = (target - _pomponOffset) * 120f - _pomponVelocity * 9f;
                _pomponVelocity = Vector3.ClampMagnitude(
                    _pomponVelocity + accel * springDt, 0.55f);
                _pomponOffset = Vector3.ClampMagnitude(
                    _pomponOffset + _pomponVelocity * springDt, 0.035f);
                _pompon.localPosition = _pomponBasePos + _pomponOffset;
                float pomponSquash = 1f - Mathf.Clamp(_pomponVelocity.magnitude * 0.10f, 0f, 0.16f);
                _pompon.localScale = new Vector3(
                    1f / Mathf.Sqrt(pomponSquash), pomponSquash, 1f / Mathf.Sqrt(pomponSquash));
            }
            if (_hotte != null)
            {
                // Rebond vertical de la hotte, déphasé par rapport aux hanches.
                float bob = State == HeroAnimState.Run || State == HeroAnimState.FastRun
                    ? Mathf.Sin(_runPhase * 2f - 0.9f) * 0.007f * SpeedFactor : 0f;
                Vector3 hp = _hotteBasePos;
                hp.y += bob;
                _hotte.localPosition = Vector3.Lerp(_hotte.localPosition, hp, k);
            }

            // Squash & stretch élastique : ressort sous-amorti vers la cible,
            // volume conservé (XZ compense Y), tête en version atténuée.
            float squashAmount = _profile.SquashAmount > 0.1f ? _profile.SquashAmount : 1f;
            float squashTarget = 1f + (pose.Squash - 1f) * squashAmount - _landSquash * 0.16f;
            // Amortissement relevé + bornes resserrées : à 11 le ressort
            // (zeta ~0,45) dépassait la cible et le torse seul écrasait
            // de ±20 % pendant que décorations/bretelles/bras (enfants
            // Hips non écrasés) restaient fixes — jours aux épaules,
            // ceinture/boucle et ourlets. Cartoon conservé, écart borné.
            float squashAccel = (squashTarget - _squash) * 150f - _squashVelocity * 16f;
            _squashVelocity += squashAccel * springDt;
            _squash = Mathf.Clamp(_squash + _squashVelocity * springDt, 0.80f, 1.18f);
            float breathe = (State == HeroAnimState.Idle || State == HeroAnimState.Celebrate
                || State == HeroAnimState.Victory)
                ? 1f + Mathf.Sin(_globalTime * 2.4f) * 0.010f : 1f;
            for (int i = 0; i < _squashParts.Count; i++)
            {
                if (_squashParts[i] == null) continue;
                float partSquash = 1f + (_squash - 1f) * _squashWeights[i];
                float widen = 1f / Mathf.Sqrt(partSquash) * breathe;
                Vector3 baseScale = _squashBaseScales[i];
                _squashParts[i].localScale = new Vector3(
                    baseScale.x * widen, baseScale.y * partSquash, baseScale.z * widen);
            }
            if (_head != null)
            {
                float headSquash = 1f + (_squash - 1f) * 0.30f;
                float headWiden = 1f / Mathf.Sqrt(headSquash);
                _head.localScale = new Vector3(
                    _headBaseScale.x * headWiden,
                    _headBaseScale.y * headSquash,
                    _headBaseScale.z * headWiden);
            }

            UpdateExpression(dt);
            UpdateBlinkAndLook(dt);
            UpdateShadow();
            UpdateSnowRate();
            UpdateRingAndFlash(dt);

            // Célébration : étincelles à chaque sommet de saut, neige à la retombée.
            if (State == HeroAnimState.Celebrate || State == HeroAnimState.Victory)
            {
                _celebrateFxTimer -= dt;
                if (_celebrateFxTimer <= 0f)
                {
                    _celebrateFxTimer = 0.483f; // période du hop (cycle 6,5 rad/s)
                    EmitSparkles(transform.TransformPoint(new Vector3(0f, 1.55f, 0f)), 7,
                        new Color(1.9f, 1.35f, 0.40f, 1f));
                    EmitSnow(GroundPoint(), 6, new Vector3(0f, 0.4f, -0.6f));
                }
            }

            // Étoiles qui tournent au-dessus de la tête après un crash.
            if (_stars != null && _stars.gameObject.activeSelf)
            {
                _stars.localRotation = Quaternion.Euler(0f, _globalTime * 220f, 0f);
                Vector3 p = _stars.localPosition;
                p.y = 1.92f + Mathf.Sin(_globalTime * 5f) * 0.05f;
                _stars.localPosition = p;
            }
        }

        /// <summary>
        /// Vitesses réelles de la racine (x = voies, y = saut, pilotées par
        /// PlayerController). Téléportations (menu, revive, changement de
        /// héros) ignorées pour ne pas déclencher un lean fantôme.
        /// </summary>
        private void TrackRootMotion(float dt)
        {
            Vector3 pos = transform.position;
            if (!_hasPrevRootPos || dt > 0.1f)
            {
                _prevRootPos = pos;
                _hasPrevRootPos = true;
                _rootVelY = 0f;
                _lateralVel = 0f;
                return;
            }
            Vector3 delta = pos - _prevRootPos;
            _prevRootPos = pos;
            if (delta.sqrMagnitude > 2.25f) // téléportation > 1,5 unité
            {
                _rootVelY = 0f;
                _lateralVel = 0f;
                return;
            }
            float k = 1f - Mathf.Exp(-dt * 14f);
            _rootVelY = Mathf.Lerp(_rootVelY, Mathf.Clamp(delta.y / dt, -22f, 16f), k);
            _lateralVel = Mathf.Lerp(_lateralVel, Mathf.Clamp(delta.x / dt, -9f, 9f), k);
        }

        /// <summary>
        /// Repère le visuel véhicule actif (frère du modèle sous
        /// Player, noms VehicleVisuals/PlayerController) et mesure
        /// son bob/roll/pitch réels pour que la pose suive
        /// l'équipement au lieu de flotter au-dessus. Recherche
        /// paresseuse bornée (les visuels sont construits à la
        /// première activation) ; ensuite, simple lecture d'état.
        /// Gère aussi le sac/hotte masqué pendant le jetpack (sinon
        /// il traverse les réservoirs) et restauré à la sortie.
        /// </summary>
        private void RefreshVehicle(float dt)
        {
            bool riding = State == HeroAnimState.HoverRide
                || State == HeroAnimState.JetFly;
            if (!riding)
            {
                _vehicle = VehicleKind.None;
                _vehicleDeltaY = 0f;
                _vehicleRollZ = 0f;
                _vehiclePitchX = 0f;
                RestoreBackpackAfterJetpack();
                return;
            }
            // Noms et baseY imposés par PlayerController.UpdatePowerVisuals.
            string[] names = VehicleNodeNames;
            float[] baseY = VehicleBaseY;
            _vehicleSearchTimer -= dt;
            Transform parent = transform.parent;
            if (parent != null && _vehicleSearchTimer <= 0f)
            {
                _vehicleSearchTimer = 0.4f;
                for (int i = 0; i < names.Length; i++)
                    if (_vehicleNodes[i] == null)
                        _vehicleNodes[i] = parent.Find(names[i]);
            }
            _vehicle = VehicleKind.None;
            _vehicleDeltaY = 0f;
            _vehicleRollZ = 0f;
            _vehiclePitchX = 0f;
            for (int i = 0; i < names.Length; i++)
            {
                Transform node = _vehicleNodes[i];
                if (node == null || !node.gameObject.activeInHierarchy)
                    continue;
                _vehicle = (VehicleKind)(i + 1);
                // Bob réel du véhicule : les hanches le suivent à
                // l'identique, le contact ne s'ouvre jamais (avant :
                // bob héros et bob véhicule désynchronisés, pieds qui
                // décollent du deck en rythme).
                _vehicleDeltaY = Mathf.Clamp(
                    node.localPosition.y - baseY[i], -0.08f, 0.08f);
                Vector3 euler = node.localRotation.eulerAngles;
                _vehiclePitchX = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x), -14f, 14f);
                _vehicleRollZ = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.z), -26f, 26f);
                break;
            }
            if (_vehicle == VehicleKind.Jetpack)
            {
                if (!_backpackHiddenForJetpack)
                {
                    _backpackHiddenForJetpack = true;
                    if (_backpack != null) _backpack.gameObject.SetActive(false);
                    if (_hotte != null) _hotte.gameObject.SetActive(false);
                }
            }
            else
            {
                RestoreBackpackAfterJetpack();
            }
        }

        private void RestoreBackpackAfterJetpack()
        {
            if (!_backpackHiddenForJetpack) return;
            _backpackHiddenForJetpack = false;
            if (_backpack != null) _backpack.gameObject.SetActive(true);
            if (_hotte != null) _hotte.gameObject.SetActive(true);
        }

        /// <summary>Esquive penchée : ressort vers l'inclinaison de la vitesse latérale.</summary>
        private void ApplyLean(ref Pose pose, float dt)
        {
            bool riding = State == HeroAnimState.HoverRide
                || State == HeroAnimState.JetFly;
            bool dodging = State == HeroAnimState.Run || State == HeroAnimState.Jump
                || State == HeroAnimState.Slide || State == HeroAnimState.FastRun
                || State == HeroAnimState.Roll || riding;
            // Se pencher DANS le déplacement (rotation Z négative = haut vers +X).
            // En véhicule, lean réduit : le véhicule roule déjà sous le
            // héros (suivi partiel dans ComputePose), le buste reste
            // plus vertical que l'engin comme un vrai pilote — avant,
            // aucun lean : board incliné à 22°, héros raide vertical,
            // chevilles « cassées » et contact pied/deck illisible.
            float target = dodging
                ? Mathf.Clamp(-_lateralVel * (riding ? 1.9f : 3.4f), -17f, 17f)
                : 0f;
            float accel = (target - _lean) * 95f - _leanVelocity * 11.5f;
            float springDt = Mathf.Min(dt, 0.033f); // stabilité à bas FPS
            _leanVelocity = Mathf.Clamp(_leanVelocity + accel * springDt, -220f, 220f);
            _lean = Mathf.Clamp(_lean + _leanVelocity * springDt, -24f, 24f);
            if (Mathf.Abs(_lean) < 0.05f) return;
            pose.Hips.z += _lean;
            pose.Hips.y += _lean * 0.45f;          // épaules qui tournent vers la voie
            pose.Head.z -= _lean * 0.48f;          // tête qui compense (regard droit)
            pose.Head.y -= _lean * 0.30f;
            pose.ArmL.z += _lean * 0.55f;          // bras qui s'écartent du côté du lean
            pose.ArmR.z += _lean * 0.55f;
            pose.HipsY -= Mathf.Abs(_lean) * 0.0016f; // léger affaissement en virage
            // Accessoires projetés vers l'extérieur du virage.
            pose.Accessory.z -= _lean * 1.15f;
            pose.Beard.z -= _lean * 0.55f;
            pose.Hat.z -= _lean * 0.70f;
            pose.Hotte.z -= _lean * 0.85f;
            pose.HairTail.z -= _lean * 1.05f;
            pose.Backpack.z -= _lean * 0.80f;
        }

        private void KickSprings(float strength)
        {
            _scarfSpring.Velocity.x += strength * 1.6f;
            _scarfSpring.Velocity.z += strength * 0.7f;
            _beardSpring.Velocity.x -= strength * 1.1f;
            _hatSpring.Velocity.x += strength * 1.3f;
            _hatSpring.Velocity.z -= strength * 0.6f;
            _hotteSpring.Velocity.x += strength * 0.9f;
            _hotteSpring.Velocity.z += strength * 0.5f;
            _hairSpring.Velocity.x += strength * 1.5f;
            _hairSpring.Velocity.z += strength * 0.8f;
            _backpackSpring.Velocity.x += strength * 0.9f;
            _backpackSpring.Velocity.z += strength * 0.5f;
            _scarfTailASpring.Velocity.x -= strength * 1.8f;
            _scarfTailASpring.Velocity.z -= strength * 0.8f;
            _scarfTailBSpring.Velocity.x -= strength * 1.4f;
            _scarfTailBSpring.Velocity.z += strength * 0.7f;
            // Bornage : chez un héros sans écharpe, ApplySpring ne consomme
            // jamais ces vitesses ; elles ne doivent pas croître sans fin.
            _scarfTailASpring.Velocity = Vector3.ClampMagnitude(_scarfTailASpring.Velocity, 420f);
            _scarfTailBSpring.Velocity = Vector3.ClampMagnitude(_scarfTailBSpring.Velocity, 420f);
        }

        private static void Apply(Transform joint, Vector3 euler, float k)
        {
            if (joint == null) return;
            joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Euler(euler), k);
        }

        /// <summary>Ressort angulaire semi-implicite : retard + dépassement
        /// cartoon, borné par maxAngle (plafond d'attachement de la pièce :
        /// au-delà, son ancre quitterait le corps — voir Simulate).</summary>
        private static void ApplySpring(Transform joint, Quaternion baseRot, ref Spring spring,
            Vector3 targetEuler, float stiffness, float damping, float dt, float maxAngle)
        {
            if (joint == null) return;
            float springDt = Mathf.Min(dt, 0.033f); // stabilité à bas FPS
            Vector3 accel = (targetEuler - spring.Angle) * stiffness - spring.Velocity * damping;
            spring.Velocity = Vector3.ClampMagnitude(
                spring.Velocity + accel * springDt, maxAngle * 6f);
            spring.Angle = Vector3.ClampMagnitude(
                spring.Angle + spring.Velocity * springDt, maxAngle);
            joint.localRotation = baseRot * Quaternion.Euler(spring.Angle);
        }

        /// <summary>Remet follow-through, squash et lean au repos exact
        /// (entrée en présentation : attachement de référence).</summary>
        private void ResetFollowThrough()
        {
            _scarfSpring = new Spring();
            _beardSpring = new Spring();
            _hatSpring = new Spring();
            _hotteSpring = new Spring();
            _hairSpring = new Spring();
            _backpackSpring = new Spring();
            _scarfTailASpring = new Spring();
            _scarfTailBSpring = new Spring();
            _pomponOffset = Vector3.zero;
            _pomponVelocity = Vector3.zero;
            _squash = 1f;
            _squashVelocity = 0f;
            _lean = 0f;
            _leanVelocity = 0f;
            _landSquash = 0f;
        }

        /// <summary>Expression effective : forcée si demandée, sinon
        /// déduite de l'état d'animation.</summary>
        private HeroExpression EffectiveExpression()
        {
            if (Expression != HeroExpression.Auto) return Expression;
            switch (State)
            {
                case HeroAnimState.Fear:
                case HeroAnimState.Captured: return HeroExpression.Fear;
                case HeroAnimState.Stumble:
                case HeroAnimState.Crash: return HeroExpression.Hurt;
                case HeroAnimState.Collect:
                case HeroAnimState.Celebrate:
                case HeroAnimState.Victory:
                case HeroAnimState.Present: return HeroExpression.Joy;
                case HeroAnimState.HoverRide:
                case HeroAnimState.JetFly: return HeroExpression.Joy;
                case HeroAnimState.FastRun:
                case HeroAnimState.Slide: return HeroExpression.Determined;
                case HeroAnimState.Jump:
                case HeroAnimState.Roll: return HeroExpression.Smile;
                default: return HeroExpression.Neutral;
            }
        }

        /// <summary>
        /// Expression faciale complète : sourcils (hauteur + inclinaison),
        /// bouche (échelle + bascule base/peur « O »/grand rire), yeux
        /// (écarquillés en peur, plissés de joie), joues qui gonflent en
        /// joie. Zéro allocation ; SetActive uniquement au changement.
        /// </summary>
        private void UpdateExpression(float dt)
        {
            float browY = 0f, browTilt = 0f, mouthScale = 1f;
            float eyeScale = 1f, cheekScale = 1f;
            int variant = 0;
            switch (EffectiveExpression())
            {
                case HeroExpression.Fear:
                    browY = 0.028f; browTilt = -13f; mouthScale = 1f;
                    eyeScale = 1.16f; cheekScale = 0.85f; variant = 1; break;
                case HeroExpression.Hurt:
                    browY = 0.016f; browTilt = -11f; mouthScale = 1f;
                    eyeScale = State == HeroAnimState.Crash ? 0.30f : 0.82f;
                    cheekScale = 0.92f; variant = 3; break;
                case HeroExpression.Joy:
                    browY = 0.014f; browTilt = 3f; mouthScale = 1f;
                    eyeScale = 0.80f; cheekScale = 1.18f; variant = 2; break;
                case HeroExpression.Smile:
                    browY = 0.008f; mouthScale = 1.08f;
                    eyeScale = 0.94f; cheekScale = 1.08f; break;
                case HeroExpression.Determined:
                    browY = -0.014f; browTilt = 13f; mouthScale = 1.04f;
                    eyeScale = 0.95f; break;
                default: // Neutral : micro-vie, sourcils qui respirent.
                    browY = Mathf.Sin(_globalTime * 1.7f) * 0.004f;
                    mouthScale = 1f + Mathf.Sin(_globalTime * 2.4f) * 0.03f;
                    break;
            }
            // Tremblement des sourcils en peur (vie, pas un masque figé).
            if (variant == 1)
                browY += Mathf.Sin(_globalTime * 43f) * 0.004f;
            _eyeExpressionScale = eyeScale;

            if (variant != _mouthVariant)
            {
                _mouthVariant = variant;
                for (int i = 0; i < _mouthBaseParts.Count; i++)
                    if (_mouthBaseParts[i] != null)
                        _mouthBaseParts[i].gameObject.SetActive(variant == 0);
                if (_mouthFear != null) _mouthFear.gameObject.SetActive(variant == 1);
                if (_mouthJoy != null) _mouthJoy.gameObject.SetActive(variant == 2);
                if (_mouthHurt != null) _mouthHurt.gameObject.SetActive(variant == 3);
            }

            float k = 1f - Mathf.Exp(-dt * 12f);
            if (_browL != null)
            {
                Vector3 p = _browLBasePos; p.y += browY;
                _browL.localPosition = Vector3.Lerp(_browL.localPosition, p, k);
                // Signe : browTilt > 0 = intérieur abaissé (déterminé),
                // < 0 = intérieur relevé (peur) — pivot au centre du sourcil.
                _browL.localRotation = Quaternion.Slerp(_browL.localRotation,
                    _browLBaseRot * Quaternion.Euler(0f, 0f, -browTilt), k);
            }
            if (_browR != null)
            {
                Vector3 p = _browRBasePos; p.y += browY;
                _browR.localPosition = Vector3.Lerp(_browR.localPosition, p, k);
                _browR.localRotation = Quaternion.Slerp(_browR.localRotation,
                    _browRBaseRot * Quaternion.Euler(0f, 0f, browTilt), k);
            }
            if (_mouth != null)
            {
                Vector3 target = new Vector3(
                    _mouthBaseScale.x * (2f - mouthScale) * 0.5f + _mouthBaseScale.x * 0.5f,
                    _mouthBaseScale.y * mouthScale,
                    _mouthBaseScale.z);
                _mouth.localScale = Vector3.Lerp(_mouth.localScale, target, k);
            }
            for (int i = 0; i < _cheeks.Count; i++)
            {
                if (_cheeks[i] == null) continue;
                Vector3 target = _cheekBaseScales[i] * cheekScale;
                _cheeks[i].localScale = Vector3.Lerp(_cheeks[i].localScale, target, k);
            }
        }

        private void UpdateBlinkAndLook(float dt)
        {
            // Clignement seul ici ; l'ouverture de base (peur écarquillée,
            // joie plissée, crash fermé) vient de _eyeExpressionScale.
            float scaleY = 1f;
            if (_blinkPhase >= 0f)
            {
                _blinkPhase += dt / 0.16f; // clignement de 0,16 s
                if (_blinkPhase >= 1f)
                {
                    _blinkPhase = -1f;
                    // Intervalle pseudo-aléatoire déterministe (pas d'allocation).
                    _blinkTimer = 2.4f + Mathf.Abs(Mathf.Sin(_globalTime * 12.9898f)) * 2.2f;
                }
                else
                {
                    scaleY = 1f - Mathf.Sin(_blinkPhase * Mathf.PI) * 0.88f;
                }
            }
            else
            {
                _blinkTimer -= dt;
                if (_blinkTimer <= 0f) _blinkPhase = 0f;
            }
            scaleY *= _eyeExpressionScale;
            for (int i = 0; i < _eyes.Count; i++)
            {
                if (_eyes[i] == null) continue;
                Vector3 s = _eyeBaseScales[i];
                s.y *= scaleY;
                _eyes[i].localScale = s;
            }

            // Regard : balade en idle/menu, droit devant en course, en l'air au saut.
            if (State == HeroAnimState.Idle || State == HeroAnimState.Celebrate
                || State == HeroAnimState.Victory || State == HeroAnimState.Present)
            {
                _lookTimer -= dt;
                if (_lookTimer <= 0f)
                {
                    _lookTimer = 1.8f + Mathf.Abs(Mathf.Sin(_globalTime * 7.13f)) * 1.6f;
                    _lookTarget = new Vector2(
                        Mathf.Sin(_globalTime * 3.7f) * 0.9f,
                        Mathf.Sin(_globalTime * 5.3f) * 0.45f);
                }
            }
            else if (State == HeroAnimState.Fear || State == HeroAnimState.Captured)
                _lookTarget = new Vector2(Mathf.Sin(_globalTime * 9f) * 0.9f, 0.5f);
            else if (State == HeroAnimState.Jump || State == HeroAnimState.Collect)
                _lookTarget = new Vector2(0f, 0.8f);
            else if (State == HeroAnimState.Slide || State == HeroAnimState.Roll)
                _lookTarget = new Vector2(0f, 0.55f);
            else _lookTarget = new Vector2(Mathf.Clamp(_lateralVel * 0.22f, -0.8f, 0.8f), -0.15f);
            _lookCurrent = Vector2.Lerp(_lookCurrent, _lookTarget, 1f - Mathf.Exp(-dt * 7f));
            for (int i = 0; i < _lookParts.Count; i++)
            {
                if (_lookParts[i] == null) continue;
                Vector3 p = _lookBasePos[i];
                float cross = State == HeroAnimState.Crash ? -Mathf.Sign(p.x) * 0.012f : 0f;
                p.x += _lookCurrent.x * 0.016f + cross;
                p.y += _lookCurrent.y * 0.013f;
                _lookParts[i].localPosition = p;
            }
        }

        // ---------- ombre de contact + effets ----------
        private Vector3 GroundPoint()
        {
            Vector3 pos = transform.position;
            return new Vector3(pos.x, _groundY + 0.07f, pos.z - 0.10f);
        }

        private void UpdateShadow()
        {
            if (_shadow == null) return;
            // Hauteur effective : saut de la racine + hop de célébration (hanches).
            float height = Mathf.Max(0f, transform.position.y - _groundY);
            if (_hips != null)
                height += Mathf.Max(0f, _hips.localPosition.y - _hipsBasePos.y) * 0.7f;
            float shrink = Mathf.Clamp(1f - height * 0.15f, 0.55f, 1f);
            // 3.1 : ancrage au sol renforcé (0,40 -> 0,55 d'alpha).
            float alpha = 0.55f * Mathf.Clamp(1f - height * 0.30f, 0.30f, 1f);
            float stretchZ = 1f;
            if (State == HeroAnimState.Slide || State == HeroAnimState.Roll) { stretchZ = 1.45f; shrink *= 1.06f; }
            else if (State == HeroAnimState.Crash || State == HeroAnimState.Captured) { stretchZ = 1.30f; shrink *= 1.10f; }
            shrink *= 1f + _landSquash * 0.14f; // l'ombre s'étale à la réception
            Vector3 pos = transform.position;
            _shadow.position = new Vector3(pos.x, _groundY + 0.02f, pos.z - 0.02f);
            _shadow.rotation = Quaternion.identity; // jamais inclinée par le lean
            _shadow.localScale = new Vector3(
                _shadowBaseScale.x * shrink, 1f, _shadowBaseScale.z * shrink * stretchZ);
            if (_shadowRenderer != null)
            {
                Color c = new Color(0.03f, 0.06f, 0.16f, alpha);
                _block.SetColor("_BaseColor", c);
                _block.SetColor("_Color", c);
                _shadowRenderer.SetPropertyBlock(_block);
            }
        }

        private void UpdateSnowRate()
        {
            if (_snow == null) return;
            float height = transform.position.y - _groundY;
            float rate = 0f;
            if (height < 0.06f)
            {
                if (State == HeroAnimState.Run && SpeedFactor > 0.05f)
                    rate = 30f * Mathf.Clamp(SpeedFactor, 0.4f, 1.7f);
                else if (State == HeroAnimState.FastRun) rate = 52f;
                else if (State == HeroAnimState.Slide || State == HeroAnimState.Roll) rate = 72f;
                else if (State == HeroAnimState.Stumble || State == HeroAnimState.Fear) rate = 24f;
            }
            if (Mathf.Abs(rate - _snowRate) < 0.5f) return;
            _snowRate = rate;
            ParticleSystem.EmissionModule emission = _snow.emission;
            emission.rateOverTime = rate;
            if (rate > 0f && !_snow.isPlaying) _snow.Play();
        }

        /// <summary>Position/taille/direction de l'émetteur neige selon l'état.</summary>
        private void UpdateSnowEmitter()
        {
            if (_snow == null) return;
            bool slide = State == HeroAnimState.Slide;
            _snow.transform.localPosition = slide
                ? new Vector3(0f, 0.07f, 0.38f)
                : new Vector3(0f, 0.07f, -0.18f);
            ParticleSystem.MainModule main = _snow.main;
            main.startSize = slide
                ? new ParticleSystem.MinMaxCurve(0.09f, 0.20f)
                : new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            // Course : spray vers l'arrière (-Z). Glissade : neige labourée
            // vers l'avant et les côtés par les talons.
            ParticleSystem.VelocityOverLifetimeModule vel = _snow.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(slide ? -1.7f : -0.9f, slide ? 1.7f : 0.9f);
            vel.y = new ParticleSystem.MinMaxCurve(0.7f, slide ? 2.3f : 1.8f);
            vel.z = slide
                ? new ParticleSystem.MinMaxCurve(1.2f, 2.6f)
                : new ParticleSystem.MinMaxCurve(-3.6f, -2.2f);
        }

        private void EmitSnow(Vector3 worldPos, int count, Vector3 velocity)
        {
            if (_snow == null || count <= 0) return;
            _emit = new ParticleSystem.EmitParams();
            _emit.position = worldPos;
            _emit.velocity = velocity;
            _emit.applyShapeToPosition = false;
            _snow.Emit(_emit, count);
        }

        private void EmitSparkles(Vector3 worldPos, int count, Color color)
        {
            if (_sparkles == null || count <= 0) return;
            _emit = new ParticleSystem.EmitParams();
            _emit.position = worldPos;
            _emit.startColor = color;
            _emit.applyShapeToPosition = false;
            _sparkles.Emit(_emit, count);
        }

        private void StartFlash(Color color)
        {
            if (_flash == null) return;
            _flashColor = color;
            _flashTimer = 0f;
            _flash.gameObject.SetActive(true);
        }

        private void UpdateRingAndFlash(float dt)
        {
            if (_shieldRing != null)
            {
                bool pulsing = _ringTimer >= 0f;
                if (pulsing)
                {
                    _ringTimer += dt;
                    float f = Mathf.Clamp01(_ringTimer / _ringDuration);
                    float ease = 1f - (1f - f) * (1f - f); // ease-out
                    float scale = Mathf.Lerp(0.65f, 1.45f, ease);
                    _shieldRing.localScale = new Vector3(scale, scale, scale);
                    _shieldRing.localPosition = new Vector3(0f, 0.55f + ease * 0.35f, 0f);
                    SetRendererAlpha(_ringRenderer,
                        new Color(0.35f, 0.85f, 1f, (1f - f) * 0.85f));
                    if (f >= 1f) _ringTimer = -1f;
                }
                else if (_shieldActive)
                {
                    _ringSpin += dt * 150f;
                    _shieldRing.localRotation = Quaternion.Euler(0f, _ringSpin, 0f);
                    float pulse = 1f + Mathf.Sin(_globalTime * 5f) * 0.035f;
                    _shieldRing.localScale = new Vector3(pulse, pulse, pulse);
                    _shieldRing.localPosition = new Vector3(0f, 0.55f, 0f);
                    SetRendererAlpha(_ringRenderer, new Color(0.35f, 0.85f, 1f,
                        0.38f + Mathf.Sin(_globalTime * 5f) * 0.08f));
                }
                else if (_shieldRing.gameObject.activeSelf)
                {
                    _shieldRing.gameObject.SetActive(false);
                }
            }
            if (_flash != null && _flashTimer >= 0f)
            {
                _flashTimer += dt;
                float f = Mathf.Clamp01(_flashTimer / 0.32f);
                float ease = 1f - (1f - f) * (1f - f);
                float scale = Mathf.Lerp(0.30f, 0.85f, ease);
                _flash.localScale = new Vector3(scale, 1f, scale);
                Color c = _flashColor;
                c.a *= 1f - f;
                SetRendererAlpha(_flashRenderer, c);
                if (f >= 1f)
                {
                    _flashTimer = -1f;
                    _flash.gameObject.SetActive(false);
                }
            }
        }

        private void SetRendererAlpha(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            _block.SetColor("_BaseColor", color);
            _block.SetColor("_Color", color);
            renderer.SetPropertyBlock(_block);
        }

        // ---------- poses ----------
        private Pose ComputePose()
        {
            Pose p = new Pose();
            p.HipsY = _hipsBasePos.y;
            p.Squash = 1f;
            float t = _stateTime;

            switch (State)
            {
                case HeroAnimState.Run:
                case HeroAnimState.FastRun:
                {
                    bool fast = State == HeroAnimState.FastRun;
                    float profileBounce = _profile.Bounce > 0.1f ? _profile.Bounce : 1f;
                    float profileArm = _profile.ArmSwing > 0.1f ? _profile.ArmSwing : 1f;
                    float profileLeg = _profile.LegSwing > 0.1f ? _profile.LegSwing : 1f;
                    float profileLean = _profile.ForwardLean > 0.1f ? _profile.ForwardLean : 1f;
                    float profileHead = _profile.HeadBob > 0.1f ? _profile.HeadBob : 1f;
                    float swing = Mathf.Sin(_runPhase);
                    float swingOpp = Mathf.Sin(_runPhase + Mathf.PI);
                    // 5.0 : harmonique 2 de foulée — la jambe atteint l'avant
                    // vite puis revient plus lentement (sinus pur = robot).
                    // Même fonction décalée de PI pour l'autre jambe : chaque
                    // jambe vit le même cycle, sans miroir instantané parfait.
                    float harm = Mathf.Sin(_runPhase * 2f);
                    float legSwing = swing + harm * 0.085f;
                    float legSwingOpp = swingOpp + harm * 0.085f;
                    // Bras en léger retard sur les jambes (phase décalée).
                    float armSwing = Mathf.Sin(_runPhase - 0.35f)
                        + Mathf.Sin((_runPhase - 0.35f) * 2f) * 0.05f;
                    float armSwingOpp = Mathf.Sin(_runPhase + Mathf.PI - 0.35f)
                        + Mathf.Sin((_runPhase + Mathf.PI - 0.35f) * 2f) * 0.05f;
                    float amp = 42f * (0.85f + 0.15f * SpeedFactor) * (fast ? 1.22f : 1f);
                    // Rebond double lissé : cos^2 (même phase/amplitude que
                    // l'ancien |cos| mais sans le cusp de vélocité qui
                    // cassait le rebond des hanches à chaque pas).
                    float bounce = 0.5f + 0.5f * Mathf.Cos(_runPhase * 2f);
                    float plant = Mathf.Pow(1f - bounce, 2f);
                    p.HipsY += (bounce * 0.078f - 0.028f) * profileBounce * (fast ? 0.82f : 1f);
                    p.HipsX = swing * 0.032f; // transfert de poids latéral
                    p.Squash = 1f + (bounce - 0.55f) * 0.085f - plant * 0.035f;
                    // Torsion buste/bassin + inclinaison avant selon la vitesse
                    // et le personnage (Amira athlétique penchée, Santa droit).
                    p.Hips = new Vector3((11f + 5f * SpeedFactor + (fast ? 13f : 0f)) * profileLean,
                        swing * 9f, swing * 3.5f);
                    // Respiration d'effort vue de dos (V3) : les épaules
                    // montent/descendent au rythme de 2 foulées, la tête
                    // roule en contrepoint du bassin — le dos « vit ».
                    float effortBreath = Mathf.Sin(_runPhase * 0.5f) *
                        (fast ? 3.2f : 2.2f);
                    p.Head = new Vector3(-7f - bounce * 3f - (fast ? 5f : 0f),
                        swingOpp * 6f * profileHead
                            + Mathf.Clamp(_lateralVel * 2.2f, -14f, 14f), // regard vers la voie visée
                        swingOpp * 2.6f * profileHead);
                    // Pompage des bras, avant-bras qui se replient en remontant.
                    // Bras qui croisent légèrement le buste (yaw opposé à
                    // la torsion des hanches) : course athlétique lisible.
                    p.ArmL = new Vector3(armSwingOpp * amp * profileArm,
                        armSwingOpp * 13f,
                        -11f - Mathf.Max(0f, armSwingOpp) * 6f - effortBreath);
                    p.ArmR = new Vector3(armSwing * amp * profileArm,
                        armSwing * 13f,
                        11f + Mathf.Max(0f, armSwing) * 6f + effortBreath);
                    // Avant-bras : flexion continue (pas de plateau Max) +
                    // roulis de poignet en retard, sens opposé par bras.
                    p.ForearmL = new Vector3(-50f - Mathf.Max(0f, armSwingOpp) * 32f
                        + Mathf.Sin(_runPhase - 1.15f) * 7f, 0f,
                        -5f - Mathf.Sin(_runPhase - 0.9f) * 6f);
                    p.ForearmR = new Vector3(-50f - Mathf.Max(0f, armSwing) * 32f
                        + Mathf.Sin(_runPhase + Mathf.PI - 1.15f) * 7f, 0f,
                        5f + Mathf.Sin(_runPhase + Mathf.PI - 0.9f) * 6f);
                    // Genou légèrement ouvert pendant la phase de levée.
                    p.LegL = new Vector3(legSwing * amp * 1.18f * profileLeg, 0f,
                        -3f - Mathf.Max(0f, swing) * 4f);
                    p.LegR = new Vector3(legSwingOpp * amp * 1.18f * profileLeg, 0f,
                        3f + Mathf.Max(0f, swingOpp) * 4f);
                    // Talon qui remonte derrière, coup de fouet à la poussée.
                    // Déroulé du pied : flexion d'appui brève quand la
                    // jambe passe sous le corps (plant), talon haut derrière.
                    float plantL = Mathf.Pow(Mathf.Max(0f, -swing), 6f);
                    float plantR = Mathf.Pow(Mathf.Max(0f, -swingOpp), 6f);
                    p.ShinL = new Vector3(Mathf.Pow(Mathf.Max(0f, swing), 1.4f) * 88f + 9f + plantL * 16f, 0f, 0f);
                    p.ShinR = new Vector3(Mathf.Pow(Mathf.Max(0f, swingOpp), 1.4f) * 88f + 9f + plantR * 16f, 0f, 0f);
                    // Écharpe qui flotte au vent, barbe qui traîne, bonnet qui danse,
                    // hotte qui balance en retard : les ressorts font le reste.
                    float wind = fast ? 16f : 0f; // écharpe/cheveux plaqués par la vitesse
                    p.Accessory = new Vector3(20f + wind + Mathf.Sin(_runPhase * 2f) * 11f, swing * 6f, swing * 9f);
                    p.Beard = new Vector3(13f + wind * 0.6f + Mathf.Sin(_runPhase * 2f - 0.6f) * 6f, 0f, swing * 4f);
                    p.Hat = new Vector3(-7f + Mathf.Sin(_runPhase * 2f - 0.4f) * 5f, 0f, swing * 6f);
                    p.Hotte = new Vector3(-4f + Mathf.Sin(_runPhase * 2f - 0.9f) * 4f, swingOpp * 4f, swingOpp * 5f);
                    p.HairTail = new Vector3(16f + wind + Mathf.Sin(_runPhase * 2f - 0.5f) * 10f, swing * 5f, swing * 11f);
                    p.Backpack = new Vector3(-3f + Mathf.Sin(_runPhase * 2f - 0.9f) * 4f, swingOpp * 4f, swingOpp * 5f);
                    break;
                }
                case HeroAnimState.Jump:
                {
                    // Piloté par la vélocité verticale réelle : montée étirée
                    // bras balanciers, sommet regroupé, descente écartée,
                    // préparation de réception quand le sol approche.
                    float rising = Mathf.Clamp01(_rootVelY / 9f);
                    float falling = Mathf.Clamp01(-_rootVelY / 10f);
                    float height = Mathf.Max(0f, transform.position.y - _groundY);
                    float landingPrep = falling * Mathf.Clamp01(1f - height / 1.1f);
                    float takeoff = Mathf.Clamp01(1f - t / 0.16f);
                    p.HipsY += 0.04f;
                    p.Squash = 1f + takeoff * 0.13f + rising * 0.05f
                        - falling * 0.03f - landingPrep * 0.06f;
                    p.Hips = new Vector3(15f - rising * 8f + landingPrep * 7f, 0f, 0f);
                    p.Head = new Vector3(-12f + falling * 5f + landingPrep * 6f, 0f, 0f);
                    // Bras : balancier bas (anticipation) -> levés -> écartés réception.
                    p.ArmL = new Vector3(-38f + takeoff * 48f, 0f,
                        -118f - rising * 22f + landingPrep * 52f);
                    p.ArmR = new Vector3(28f + takeoff * 38f, 0f,
                        118f + rising * 22f - landingPrep * 52f);
                    p.ForearmL = new Vector3(-18f - rising * 16f - falling * 10f, 0f, 0f);
                    p.ForearmR = new Vector3(-18f - rising * 16f - falling * 10f, 0f, 0f);
                    // Ciseaux aériens doux en descente (jamais figés),
                    // qui se referment à la préparation de réception.
                    float scissor = Mathf.Sin(t * 7.5f) * falling * (1f - landingPrep);
                    p.LegL = new Vector3(-58f + landingPrep * 34f + scissor * 9f, 0f, -6f);
                    p.ShinL = new Vector3(62f - landingPrep * 40f - scissor * 7f, 0f, 0f);
                    p.LegR = new Vector3(34f - landingPrep * 22f - scissor * 9f, 0f, 6f);
                    p.ShinR = new Vector3(18f + landingPrep * 14f + scissor * 6f, 0f, 0f);
                    p.ForearmL.z = -10f - rising * 12f + scissor * 8f;
                    p.ForearmR.z = 10f + rising * 12f - scissor * 8f;
                    p.Accessory = new Vector3(30f + rising * 14f - falling * 10f, 0f, scissor * 5f);
                    p.Beard = new Vector3(18f + rising * 12f - falling * 16f, 0f, 0f);
                    p.Hat = new Vector3(-10f - rising * 12f + falling * 8f, 0f, 4f);
                    p.Hotte = new Vector3(-6f - rising * 8f + falling * 6f, 0f, 0f);
                    p.HairTail = new Vector3(34f + rising * 16f - falling * 12f, 0f, scissor * 7f);
                    p.Backpack = new Vector3(-8f - rising * 9f + falling * 7f, 0f, 0f);
                    break;
                }
                case HeroAnimState.Slide:
                {
                    // Entrée étirée puis écrasée, hanches basses, buste en
                    // arrière, léger roulis, bras traînants qui raclent la neige.
                    float entryRaw = Mathf.Clamp01(t / 0.18f);
                    float entry = entryRaw * entryRaw * (3f - 2f * entryRaw); // smoothstep
                    float wobble = Mathf.Sin(_globalTime * 9f);
                    // Niko : glissade spectaculaire (plus couchée, bras écartés).
                    float drama = _profile.SlideDrama > 0.1f ? _profile.SlideDrama : 1f;
                    p.HipsY = Mathf.Lerp(_hipsBasePos.y, 0.40f - (drama - 1f) * 0.05f, entry);
                    p.Squash = 1f + (1f - entry) * 0.08f - entry * 0.07f;
                    p.Hips = new Vector3(-52f * entry * (0.78f + drama * 0.22f),
                        wobble * 3f * drama, wobble * 2.5f * drama);
                    p.Head = new Vector3(38f * entry, Mathf.Sin(_globalTime * 7f) * 3f, wobble * 2f);
                    p.ArmL = new Vector3(42f, 0f, -44f * drama - wobble * 5f);
                    p.ArmR = new Vector3(42f, 0f, 44f * drama - wobble * 5f);
                    float wobble2 = Mathf.Sin(_globalTime * 13.7f + 0.8f);
                    p.ForearmL = new Vector3(-12f + wobble2 * 6f, 0f, -8f - wobble * 5f);
                    p.ForearmR = new Vector3(-12f - wobble2 * 6f, 0f, 8f - wobble * 5f);
                    // Ciseaux léger : une jambe tendue, l'autre semi-repliée.
                    p.LegL = new Vector3(-36f + wobble * 3f, 0f, -5f);
                    p.LegR = new Vector3(-28f - wobble * 3f, 0f, 5f);
                    p.ShinL = new Vector3(3f + wobble2 * 3f, 0f, 0f);
                    p.ShinR = new Vector3(13f - wobble2 * 3f, 0f, 0f);
                    p.Accessory = new Vector3(-30f, 0f, 6f + wobble * 4f); // écharpe au sol
                    p.Beard = new Vector3(-14f, 0f, 0f);                    // barbe projetée
                    p.Hat = new Vector3(12f, 0f, -5f);
                    p.Hotte = new Vector3(16f, 0f, wobble * 3f);
                    p.HairTail = new Vector3(-26f, 0f, 7f + wobble * 5f);   // cheveux au sol
                    p.Backpack = new Vector3(14f, 0f, wobble * 3f);
                    break;
                }
                case HeroAnimState.Stumble:
                {
                    // Moulinet de bras désespéré, buste qui tangue, pas chassés.
                    float decay = 1f - Mathf.Clamp01(t / 0.65f);
                    float wobble = Mathf.Sin(t * 26f) * decay;
                    float windmill = Mathf.Sin(t * 19f) * decay;
                    p.HipsY += Mathf.Abs(Mathf.Sin(t * 13f)) * 0.055f * decay;
                    p.HipsX = wobble * 0.045f;
                    p.Squash = 1f - Mathf.Abs(wobble) * 0.07f;
                    p.Hips = new Vector3(17f + wobble * 15f, wobble * 12f, wobble * 9f);
                    p.Head = new Vector3(-9f, -wobble * 14f, wobble * 11f);
                    p.ArmL = new Vector3(windmill * 95f, 0f, -72f);
                    p.ArmR = new Vector3(-windmill * 95f, 0f, 72f);
                    p.ForearmL = new Vector3(-34f + windmill * 22f, 0f, 0f);
                    p.ForearmR = new Vector3(-34f - windmill * 22f, 0f, 0f);
                    p.LegL = new Vector3(-30f + wobble * 16f, 0f, -9f);
                    p.LegR = new Vector3(22f - wobble * 16f, 0f, 9f);
                    p.ShinL = new Vector3(34f, 0f, 0f);
                    p.ShinR = new Vector3(14f, 0f, 0f);
                    p.Accessory = new Vector3(wobble * 30f, 0f, wobble * 18f);
                    p.Beard = new Vector3(wobble * 20f, 0f, wobble * 12f);
                    p.Hat = new Vector3(-wobble * 16f, 0f, wobble * 14f);
                    p.Hotte = new Vector3(wobble * 12f, 0f, wobble * 10f);
                    break;
                }
                case HeroAnimState.Crash:
                {
                    // Chute en avant, impact écrasé, sonné (tête qui oscille,
                    // yeux fermés), accessoires qui retombent en désordre.
                    float settle = Mathf.Clamp01(t * 3.5f);
                    float impact = Mathf.Exp(-t * 5f) * Mathf.Sin(Mathf.Min(t * 9f, Mathf.PI));
                    p.HipsY = Mathf.Lerp(_hipsBasePos.y, 0.36f, settle);
                    p.Squash = 1f - impact * 0.18f - settle * 0.04f;
                    p.Hips = new Vector3(76f * settle, 0f, 6f * settle);
                    p.Head = new Vector3(-52f * settle, Mathf.Sin(_globalTime * 3f) * 9f, Mathf.Sin(_globalTime * 2.2f) * 7f);
                    p.ArmL = new Vector3(-68f, 0f, -52f);
                    p.ArmR = new Vector3(-58f, 0f, 58f);
                    p.ForearmL = new Vector3(-18f, 0f, 0f);
                    p.ForearmR = new Vector3(-28f, 0f, 0f);
                    p.LegL = new Vector3(-14f, 0f, -10f);
                    p.LegR = new Vector3(12f, 0f, 12f);
                    p.ShinL = new Vector3(38f, 0f, 0f);
                    p.ShinR = new Vector3(52f, 0f, 0f);
                    p.Accessory = new Vector3(26f, 0f, 14f);
                    p.Beard = new Vector3(-24f * settle, 0f, 8f); // barbe étalée au sol
                    p.Hat = new Vector3(20f * settle, 0f, -16f * settle); // bonnet de travers
                    p.Hotte = new Vector3(18f * settle, 0f, 12f * settle);
                    break;
                }
                case HeroAnimState.Celebrate:
                case HeroAnimState.Victory:
                case HeroAnimState.Present:
                {
                    // Anticipation accroupie -> saut étiré -> réception écrasée, en boucle.
                    // En signature (victoire/présentation), chaque personnage
                    // joue SA figure : Niko saut de victoire, Zia danse
                    // acrobatique, Kai observation, Amira pose championne,
                    // Santa rire ventre tremblant.
                    bool present = State == HeroAnimState.Present;
                    float hopScale = _profile.CelebrateHop > 0.1f ? _profile.CelebrateHop : 1f;
                    float cycle = t * 6.5f;
                    // Present (sélection/rotation 360°) : MÊME pose
                    // signature que Celebrate/Victory mais TENUE — hop et
                    // crouch figés à une valeur lisible, balancement lent
                    // (2,3 rad/s au lieu de 13). Avant, Present partageait
                    // le saut Celebrate : hanches +0,21, squash cible
                    // 0,87..1,10, jambes repliées, secousse 2 Hz ; chaque
                    // pièce (parents/ressorts/poids de squash différents)
                    // bougeait différemment et semblait se détacher.
                    float hop = present ? 0.35f : Mathf.Abs(Mathf.Sin(cycle));
                    float crouch = present ? 0.12f
                        : Mathf.Pow(Mathf.Max(0f, -Mathf.Cos(cycle)), 2f);
                    float wave = present ? Mathf.Sin(t * 2.3f) : Mathf.Sin(t * 13f);
                    p.HipsY += hop * 0.21f * hopScale - crouch * 0.05f;
                    p.Squash = 1f + hop * 0.10f - crouch * 0.13f;
                    p.Hips = new Vector3(-4f + crouch * 9f, wave * 7f, wave * 4f);
                    p.Head = new Vector3(-13f + crouch * 8f, 0f, wave * 6f);
                    p.ArmL = new Vector3(crouch * 28f, 0f, -158f + wave * 16f + crouch * 42f);
                    p.ArmR = new Vector3(crouch * 28f, 0f, 158f - wave * 16f - crouch * 42f);
                    p.ForearmL = new Vector3(-12f, 0f, wave * 15f);
                    p.ForearmR = new Vector3(-12f, 0f, -wave * 15f);
                    p.LegL = new Vector3(-16f * hop - crouch * 22f, 0f, -7f);
                    p.LegR = new Vector3(12f * hop - crouch * 22f, 0f, 7f);
                    p.ShinL = new Vector3(24f * hop + crouch * 34f, 0f, 0f);
                    p.ShinR = new Vector3(16f * hop + crouch * 34f, 0f, 0f);
                    p.Accessory = new Vector3(-16f + wave * 11f, 0f, wave * 11f);
                    p.Beard = new Vector3(-8f + hop * 14f, 0f, wave * 5f);
                    p.Hat = new Vector3(-6f - hop * 8f, 0f, wave * 7f);
                    p.Hotte = new Vector3(-6f + hop * 7f, 0f, wave * 6f);
                    p.HairTail = new Vector3(-14f + wave * 13f, 0f, wave * 14f);
                    p.Backpack = new Vector3(-6f + hop * 7f, 0f, wave * 6f);

                    if (_signature || State != HeroAnimState.Celebrate)
                    {
                        float dance = present ? Mathf.Sin(t * 2.6f) * 0.45f : Mathf.Sin(t * 9.5f);
                        switch (Character)
                        {
                            case CharacterId.Zia:
                                // Danse acrobatique : hanches qui roulent,
                                // bras en vague opposée, petit twist.
                                p.Hips = new Vector3(-2f + crouch * 6f, dance * 26f, dance * 10f);
                                p.HipsX = dance * 0.055f;
                                p.ArmL = new Vector3(dance * 40f, 0f, -128f + dance * 34f);
                                p.ArmR = new Vector3(-dance * 40f, 0f, 128f + dance * 34f);
                                p.Head = new Vector3(-8f, dance * 18f, dance * 9f);
                                p.LegL = new Vector3(-24f * hop - crouch * 18f, 0f, -12f);
                                p.LegR = new Vector3(18f * hop - crouch * 18f, 0f, 12f);
                                // Couettes projetées par le twist de danse.
                                p.HairTail = new Vector3(-10f, dance * 14f, dance * 16f);
                                break;
                            case CharacterId.Kai:
                                // Observation : main en visière, tête qui
                                // balaye l'horizon, sauts contenus.
                                p.HipsY = _hipsBasePos.y + hop * 0.07f;
                                // Observation : main droite en visière au
                                // front, bras gauche qui pointe l'horizon
                                // (les jumelles restent au cou, solidaires).
                                p.ArmR = new Vector3(-62f, 0f, 70f);
                                p.ForearmR = new Vector3(-150f, 0f, -38f);
                                p.ArmL = new Vector3(-88f + Mathf.Sin(t * 1.7f) * 10f, 0f, -18f);
                                p.ForearmL = new Vector3(-8f, 0f, 0f);
                                p.Head = new Vector3(-6f, Mathf.Sin(t * 1.7f) * 34f, 0f);
                                p.Hips = new Vector3(2f, Mathf.Sin(t * 1.7f) * 12f, 0f);
                                break;
                            case CharacterId.Amira:
                                // Pose championne : un poing au ciel, l'autre
                                // sur la hanche, menton haut entre les sauts.
                                // Poing champion qui pompe au rythme du saut.
                                p.ArmR = new Vector3(-10f * hop, 0f, 168f - crouch * 34f - hop * 10f);
                                p.ForearmR = new Vector3(-8f, 0f, -10f);
                                p.ArmL = new Vector3(18f, 0f, -58f);
                                p.ForearmL = new Vector3(-78f, 0f, 24f);
                                p.Head = new Vector3(-16f + crouch * 6f, wave * 5f, wave * 3f);
                                p.LegL = new Vector3(-10f - crouch * 16f, 0f, -11f);
                                p.LegR = new Vector3(8f - crouch * 16f, 0f, 11f);
                                break;
                            case CharacterId.Santa:
                                // Rire « ho ho ho » : mains sur le ventre,
                                // buste qui secoue, barbe qui tremble.
                                float laugh = present ? Mathf.Sin(t * 3.2f) * 0.35f : Mathf.Sin(t * 15f);
                                p.HipsY = _hipsBasePos.y + hop * 0.09f;
                                p.Squash = 1f + laugh * 0.045f + hop * 0.05f;
                                p.Hips = new Vector3(-7f + laugh * 4f, wave * 5f, wave * 3f);
                                p.Head = new Vector3(-15f + laugh * 5f, 0f, wave * 4f);
                                p.ArmL = new Vector3(-38f + laugh * 7f, 0f, -34f);
                                p.ArmR = new Vector3(-38f - laugh * 7f, 0f, 34f);
                                p.ForearmL = new Vector3(-62f, 0f, 16f);
                                p.ForearmR = new Vector3(-62f, 0f, -16f);
                                p.Beard = new Vector3(-6f + laugh * 9f, 0f, wave * 5f);
                                break;
                            default:
                                if ((int)Character == 5)
                                {
                                    // Elaphe (planche saut) : bras ouverts en
                                    // V, une jambe repliée, queue de cheval
                                    // qui fouette, tête penchée joyeuse.
                                    p.ArmL = new Vector3(-10f, 0f, -152f + wave * 12f);
                                    p.ArmR = new Vector3(-10f, 0f, 152f - wave * 12f);
                                    p.ForearmL = new Vector3(-8f, 0f, wave * 14f);
                                    p.ForearmR = new Vector3(-8f, 0f, -wave * 14f);
                                    p.Head = new Vector3(-12f, wave * 6f, 9f + wave * 5f);
                                    p.LegL = new Vector3(-18f * hop - crouch * 20f, 0f, -10f);
                                    p.LegR = new Vector3(26f * hop - crouch * 16f, 0f, 12f);
                                    p.ShinL = new Vector3(30f * hop + crouch * 30f, 0f, 0f);
                                    p.ShinR = new Vector3(74f * hop + crouch * 30f, 0f, 0f);
                                    p.HairTail = new Vector3(-18f + wave * 16f, wave * 10f, wave * 20f);
                                    p.Backpack = new Vector3(-6f + hop * 8f, 0f, wave * 7f);
                                }
                                else if ((int)Character == 6)
                                {
                                    // Arsalan (planche saut) : double poing
                                    // au ciel, jambes écartées en comète,
                                    // épi qui frétille.
                                    p.ArmL = new Vector3(-16f * hop, 0f, -166f + crouch * 30f + wave * 8f);
                                    p.ArmR = new Vector3(-16f * hop, 0f, 166f - crouch * 30f - wave * 8f);
                                    p.ForearmL = new Vector3(-24f, 0f, 10f);
                                    p.ForearmR = new Vector3(-24f, 0f, -10f);
                                    p.Head = new Vector3(-15f + crouch * 6f, wave * 5f, wave * 4f);
                                    p.LegL = new Vector3(-30f * hop - crouch * 22f, 0f, -14f);
                                    p.LegR = new Vector3(20f * hop - crouch * 22f, 0f, 14f);
                                    p.ShinL = new Vector3(46f * hop + crouch * 34f, 0f, 0f);
                                    p.ShinR = new Vector3(58f * hop + crouch * 34f, 0f, 0f);
                                    p.HairTail = new Vector3(-12f + wave * 18f, wave * 8f, wave * 16f);
                                    p.Backpack = new Vector3(-6f + hop * 8f, 0f, wave * 7f);
                                }
                                else
                                {
                                    // Niko : saut de victoire, double poing
                                    // pompé, écharpe en fête.
                                    p.ArmL = new Vector3(-14f + crouch * 34f - hop * 12f, 0f, -142f + wave * 14f);
                                    p.ArmR = new Vector3(-14f + crouch * 34f - hop * 12f, 0f, 142f - wave * 14f);
                                    p.Accessory = new Vector3(-22f + wave * 16f, wave * 10f, wave * 18f);
                                    p.LegL = new Vector3(-34f * hop - crouch * 24f, 0f, -9f);
                                    p.ShinL = new Vector3(52f * hop + crouch * 36f, 0f, 0f);
                                }
                                break;
                        }
                    }
                    if (present)
                    {
                        // Pieds plantés, squash de respiration seulement,
                        // follow-through au quart : l'inspection 360°
                        // montre l'attachement réel, identique en course.
                        float breathe = Mathf.Sin(t * 2.1f);
                        p.HipsY = _hipsBasePos.y + breathe * 0.008f;
                        p.HipsX = Mathf.Sin(t * 1.4f) * 0.008f;
                        p.Squash = 1f + breathe * 0.012f;
                        p.LegL = new Vector3(-2f, 0f, -5f);
                        p.LegR = new Vector3(2f, 0f, 5f);
                        p.ShinL = new Vector3(3f, 0f, 0f);
                        p.ShinR = new Vector3(3f, 0f, 0f);
                        p.Accessory *= 0.30f;
                        p.Beard *= 0.30f;
                        p.Hat *= 0.30f;
                        p.Hotte *= 0.30f;
                        p.HairTail *= 0.35f;
                        p.Backpack *= 0.30f;
                    }
                    break;
                }
                case HeroAnimState.HoverRide:
                {
                    // Pose PAR VÉHICULE (détecté dans RefreshVehicle) :
                    // HipsY absolu calculé pour pieds PLANTÉS sur le
                    // deck/les repose-pieds (jambe ~0,76 de descente
                    // hanche->semelle en pose fléchie), mains au guidon
                    // quand il y en a un, + suivi du bob réel du
                    // véhicule et de son roll/pitch à 55 % (le pilote
                    // reste plus vertical que l'engin). Aucun bob
                    // hanches autonome : il décollait les pieds.
                    float sway = Mathf.Sin(_globalTime * 3.8f);
                    float bob = Mathf.Sin(_globalTime * 7.5f);
                    p.Squash = 1f + bob * 0.012f;
                    p.Accessory = new Vector3(36f + bob * 5f, sway * 8f, sway * 10f);
                    p.Beard = new Vector3(20f, 0f, sway * 5f);
                    p.Hat = new Vector3(-12f, 0f, -sway * 5f);
                    p.Hotte = new Vector3(-8f, sway * 5f, sway * 6f);
                    p.HairTail = new Vector3(38f, sway * 8f, sway * 12f);
                    p.Backpack = new Vector3(-6f, sway * 5f, sway * 6f);
                    switch (_vehicle)
                    {
                        case VehicleKind.Scooter:
                            // Deck dessus 0,27, patins z=+0,14/-0,22,
                            // poignées y=1,14 z=0,40 x=±0,26.
                            p.HipsY = 1.02f;
                            p.Hips = new Vector3(11f, -6f, sway * 2.5f);
                            p.Head = new Vector3(-7f, 5f, -sway * 1.5f);
                            p.ArmL = new Vector3(-37f, 0f, 7f);
                            p.ArmR = new Vector3(-37f, 0f, -7f);
                            p.ForearmL = new Vector3(-27f, 0f, -6f);
                            p.ForearmR = new Vector3(-27f, 0f, 6f);
                            p.LegL = new Vector3(-26f, 0f, 6f);
                            p.LegR = new Vector3(16f, 0f, -6f);
                            p.ShinL = new Vector3(30f, 0f, 0f);
                            p.ShinR = new Vector3(6f, 0f, 0f);
                            break;
                        case VehicleKind.Skate:
                            // Deck dessus 0,24, stance de skate buste
                            // tourné, bras d'équilibre, pieds décalés.
                            p.HipsY = 0.98f;
                            p.Hips = new Vector3(14f, -26f + sway * 4f, sway * 4f);
                            p.Head = new Vector3(-8f, 21f - sway * 4f, -sway * 2f);
                            p.ArmL = new Vector3(-16f + sway * 9f, 0f, -84f + bob * 6f);
                            p.ArmR = new Vector3(22f - sway * 9f, 0f, 74f - bob * 6f);
                            p.ForearmL = new Vector3(-22f, 0f, -12f);
                            p.ForearmR = new Vector3(-34f, 0f, 14f);
                            p.LegL = new Vector3(-30f, 0f, 5f);
                            p.LegR = new Vector3(18f, 0f, -5f);
                            p.ShinL = new Vector3(36f, 0f, 0f);
                            p.ShinR = new Vector3(8f, 0f, 0f);
                            break;
                        case VehicleKind.Moto:
                            // Assis astride : selle dessus 0,75,
                            // repose-pieds y=0,43 x=±0,34, poignées
                            // y=0,89 z=0,39. Cuisses écartées autour
                            // du réservoir, buste penché au guidon.
                            p.HipsY = 0.99f;
                            p.Hips = new Vector3(17f, sway * 2f, sway * 2f);
                            p.Head = new Vector3(-11f, -sway * 2f, -sway * 1.5f);
                            p.ArmL = new Vector3(-41f, 0f, 5f);
                            p.ArmR = new Vector3(-41f, 0f, -5f);
                            p.ForearmL = new Vector3(-17f, 0f, -5f);
                            p.ForearmR = new Vector3(-17f, 0f, 5f);
                            p.LegL = new Vector3(-58f, 0f, -16f);
                            p.LegR = new Vector3(-58f, 0f, 16f);
                            p.ShinL = new Vector3(88f, 0f, 0f);
                            p.ShinR = new Vector3(88f, 0f, 0f);
                            break;
                        default:
                            // Hoverboard (PlayerController) : racine
                            // joueur soulevée +0,30, deck dessus à
                            // -0,095 dans le repère héros, patins
                            // diagonaux z=±0,34. Avant : hanches +0,03
                            // et pied arrière 0,10 plus haut que
                            // l'avant — flottement net au-dessus du
                            // deck. Crouch planté sur les patins.
                            p.HipsY = 0.645f;
                            p.HipsX = sway * 0.02f;
                            p.Hips = new Vector3(16f, -18f + sway * 5f, sway * 5f);
                            p.Head = new Vector3(-10f, 16f - sway * 5f, -sway * 3f);
                            p.ArmL = new Vector3(-18f + sway * 10f, 0f, -86f + bob * 7f);
                            p.ArmR = new Vector3(24f - sway * 10f, 0f, 72f - bob * 7f);
                            p.ForearmL = new Vector3(-24f, 0f, -12f);
                            p.ForearmR = new Vector3(-38f, 0f, 14f);
                            p.LegL = new Vector3(-32f, 0f, -9f);
                            p.LegR = new Vector3(22f, 0f, 9f);
                            p.ShinL = new Vector3(38f, 0f, 0f);
                            p.ShinR = new Vector3(2f, 0f, 0f);
                            break;
                    }
                    p.HipsY += _vehicleDeltaY;
                    p.Hips.x += _vehiclePitchX * 0.55f;
                    p.Hips.z += _vehicleRollZ * 0.55f;
                    break;
                }
                case HeroAnimState.JetFly:
                {
                    // Idem par véhicule volant : héros DANS/SUR
                    // l'avion visible en vol, jamais en l'air à côté.
                    float bank = Mathf.Sin(_globalTime * 2.9f);
                    float bob = Mathf.Sin(_globalTime * 5.6f);
                    p.Squash = 1f + bob * 0.010f;
                    p.Accessory = new Vector3(44f + bob * 6f, bank * 9f, bank * 12f);
                    p.Beard = new Vector3(24f, 0f, bank * 6f);
                    p.Hat = new Vector3(-14f, 0f, -bank * 6f);
                    p.Hotte = new Vector3(-10f, bank * 6f, bank * 7f);
                    p.HairTail = new Vector3(46f, bank * 9f, bank * 14f);
                    p.Backpack = new Vector3(-8f, bank * 6f, bank * 7f);
                    switch (_vehicle)
                    {
                        case VehicleKind.FlyingVehicle:
                            // Assis sur la selle (dessus 0,69),
                            // pieds marchepieds y=0,37 x=±0,35,
                            // mains poignées latérales y=0,72.
                            p.HipsY = 0.88f;
                            p.Hips = new Vector3(13f, bank * 3f, bank * 4f);
                            p.Head = new Vector3(-10f, -bank * 5f, -bank * 3f);
                            p.ArmL = new Vector3(-27f, 0f, -11f);
                            p.ArmR = new Vector3(-27f, 0f, 11f);
                            p.ForearmL = new Vector3(-15f, 0f, -6f);
                            p.ForearmR = new Vector3(-15f, 0f, 6f);
                            p.LegL = new Vector3(-62f, 0f, -18f);
                            p.LegR = new Vector3(-62f, 0f, 18f);
                            p.ShinL = new Vector3(92f, 0f, 0f);
                            p.ShinR = new Vector3(92f, 0f, 0f);
                            break;
                        case VehicleKind.Jetpack:
                            // Propulsé dorsal : buste penché avant,
                            // bras en stabilisateurs arrière, jambes
                            // tendues jointes, flammes sous les pieds.
                            p.HipsY = 0.85f;
                            p.HipsX = bank * 0.025f;
                            p.Hips = new Vector3(23f + bob * 2f, bank * 4f, bank * 5f);
                            p.Head = new Vector3(-19f, -bank * 5f, -bank * 3f);
                            p.ArmL = new Vector3(29f + bob * 5f, 0f, -39f + bank * 8f);
                            p.ArmR = new Vector3(29f - bob * 5f, 0f, 39f + bank * 8f);
                            p.ForearmL = new Vector3(-11f, 0f, -14f);
                            p.ForearmR = new Vector3(-11f, 0f, 14f);
                            p.LegL = new Vector3(17f, 0f, -5f);
                            p.LegR = new Vector3(21f, 0f, 5f);
                            p.ShinL = new Vector3(9f, 0f, 0f);
                            p.ShinR = new Vector3(11f, 0f, 0f);
                            break;
                        default:
                            // Mini-avion (PlayerController) : debout
                            // sur les repose-pieds (dessus ~0,00),
                            // bras en ailes. Avant : hanches +0,06
                            // et jambes repliées, pieds ~0,10
                            // au-dessus des repose-pieds.
                            p.HipsY = 0.76f;
                            p.HipsX = bank * 0.025f;
                            p.Hips = new Vector3(10f + bob * 1.5f, bank * 5f, bank * 6f);
                            p.Head = new Vector3(-14f, -bank * 6f, -bank * 4f);
                            p.ArmL = new Vector3(-8f + bob * 5f, 0f, -104f + bank * 9f);
                            p.ArmR = new Vector3(-8f - bob * 5f, 0f, 104f + bank * 9f);
                            p.ForearmL = new Vector3(-10f, 0f, -18f);
                            p.ForearmR = new Vector3(-10f, 0f, 18f);
                            p.LegL = new Vector3(10f, 0f, -10f);
                            p.LegR = new Vector3(14f, 0f, 10f);
                            p.ShinL = new Vector3(12f, 0f, 0f);
                            p.ShinR = new Vector3(10f, 0f, 0f);
                            break;
                    }
                    p.HipsY += _vehicleDeltaY;
                    p.Hips.x += _vehiclePitchX * 0.55f;
                    p.Hips.z += _vehicleRollZ * 0.55f;
                    break;
                }
                case HeroAnimState.Land:
                {
                    // Réception : accroupi écrasé, bras balanciers, puis
                    // remontée élastique (le ressort squash fait le reste).
                    float f = Mathf.Clamp01(t / 0.30f);
                    float dip = Mathf.Sin(f * Mathf.PI);
                    p.HipsY -= dip * 0.13f;
                    p.Squash = 1f - dip * 0.15f + f * f * 0.05f;
                    p.Hips = new Vector3(20f * dip, 0f, 0f);
                    p.Head = new Vector3(-10f * dip, 0f, 0f);
                    p.ArmL = new Vector3(28f * dip, 0f, -52f * dip - 10f);
                    p.ArmR = new Vector3(28f * dip, 0f, 52f * dip + 10f);
                    p.ForearmL = new Vector3(-30f * dip, 0f, 0f);
                    p.ForearmR = new Vector3(-30f * dip, 0f, 0f);
                    p.LegL = new Vector3(-26f * dip, 0f, -6f);
                    p.LegR = new Vector3(-20f * dip, 0f, 6f);
                    p.ShinL = new Vector3(48f * dip, 0f, 0f);
                    p.ShinR = new Vector3(42f * dip, 0f, 0f);
                    p.Accessory = new Vector3(-18f * dip, 0f, 0f);
                    p.Beard = new Vector3(-14f * dip, 0f, 0f);
                    p.Hat = new Vector3(10f * dip, 0f, 0f);
                    p.Hotte = new Vector3(12f * dip, 0f, 0f);
                    p.HairTail = new Vector3(-20f * dip, 0f, 0f);
                    p.Backpack = new Vector3(12f * dip, 0f, 0f);
                    break;
                }
                case HeroAnimState.Roll:
                {
                    // Roulade avant : hanches qui pivotent de 360°, corps
                    // regroupé en boule, accessoires en retard.
                    float f = Mathf.Clamp01(t / 0.55f);
                    float tuck = Mathf.Sin(f * Mathf.PI);
                    p.HipsY = Mathf.Lerp(_hipsBasePos.y, 0.42f, tuck);
                    p.Squash = 1f - tuck * 0.10f;
                    p.Hips = new Vector3(f * 360f, 0f, 0f);
                    p.Head = new Vector3(34f * tuck, 0f, 0f);
                    p.ArmL = new Vector3(-72f * tuck, 0f, -18f * tuck);
                    p.ArmR = new Vector3(-72f * tuck, 0f, 18f * tuck);
                    p.ForearmL = new Vector3(-88f * tuck, 0f, 0f);
                    p.ForearmR = new Vector3(-88f * tuck, 0f, 0f);
                    p.LegL = new Vector3(-88f * tuck, 0f, -6f);
                    p.LegR = new Vector3(-82f * tuck, 0f, 6f);
                    p.ShinL = new Vector3(112f * tuck, 0f, 0f);
                    p.ShinR = new Vector3(106f * tuck, 0f, 0f);
                    p.Accessory = new Vector3(34f * tuck, 0f, 8f * tuck);
                    p.Beard = new Vector3(22f * tuck, 0f, 0f);
                    p.Hat = new Vector3(-18f * tuck, 0f, 0f);
                    p.Hotte = new Vector3(-14f * tuck, 0f, 0f);
                    p.HairTail = new Vector3(38f * tuck, 0f, 10f * tuck);
                    p.Backpack = new Vector3(-14f * tuck, 0f, 0f);
                    break;
                }
                case HeroAnimState.Fear:
                {
                    // Peur en course : tremblement rapide, bras levés en
                    // garde, tête tournée vers le poursuivant (arrière).
                    float tremble = Mathf.Sin(_globalTime * 46f);
                    float tremble2 = Mathf.Sin(_globalTime * 61f + 1.7f);
                    float swing = Mathf.Sin(_runPhase);
                    float swingOpp = Mathf.Sin(_runPhase + Mathf.PI);
                    p.HipsY += Mathf.Abs(Mathf.Cos(_runPhase)) * 0.06f;
                    p.HipsX = tremble * 0.014f;
                    p.Squash = 0.96f + tremble * 0.015f;
                    p.Hips = new Vector3(18f, swing * 7f, tremble * 2.5f);
                    p.Head = new Vector3(-4f, -52f + tremble * 7f, tremble * 4f);
                    p.ArmL = new Vector3(-58f + tremble * 15f, 0f, -92f + tremble2 * 6f);
                    p.ArmR = new Vector3(-58f - tremble2 * 15f, 0f, 92f - tremble * 6f);
                    p.ForearmL = new Vector3(-34f + tremble2 * 10f, 0f, -18f);
                    p.ForearmR = new Vector3(-34f - tremble * 10f, 0f, 18f);
                    p.LegL = new Vector3(swing * 52f, 0f, -4f);
                    p.LegR = new Vector3(swingOpp * 52f, 0f, 4f);
                    p.ShinL = new Vector3(Mathf.Max(0f, swing) * 80f + 10f, 0f, 0f);
                    p.ShinR = new Vector3(Mathf.Max(0f, swingOpp) * 80f + 10f, 0f, 0f);
                    p.Accessory = new Vector3(24f, 0f, tremble * 9f);
                    p.Beard = new Vector3(12f, 0f, tremble * 6f);
                    p.Hat = new Vector3(-8f, 0f, tremble * 7f);
                    p.Hotte = new Vector3(-4f, 0f, tremble * 5f);
                    p.HairTail = new Vector3(22f, 0f, tremble * 11f);
                    p.Backpack = new Vector3(-3f, 0f, tremble * 5f);
                    break;
                }
                case HeroAnimState.Collect:
                {
                    // Collecte : petit bond bras vers le cadeau, puis retour.
                    float f = Mathf.Clamp01(t / 0.45f);
                    float pop = Mathf.Sin(f * Mathf.PI);
                    float swing = Mathf.Sin(_runPhase);
                    float swingOpp = Mathf.Sin(_runPhase + Mathf.PI);
                    p.HipsY += pop * 0.10f + Mathf.Abs(Mathf.Cos(_runPhase)) * 0.04f;
                    p.Squash = 1f + pop * 0.07f;
                    p.Hips = new Vector3(8f - pop * 8f, swing * 6f, swing * 3f);
                    p.Head = new Vector3(-12f * pop, 0f, swing * 4f);
                    p.ArmL = new Vector3(-96f * pop + swingOpp * 24f, 0f, -34f * pop - 10f);
                    p.ArmR = new Vector3(-96f * pop + swing * 24f, 0f, 34f * pop + 10f);
                    p.ForearmL = new Vector3(-24f * pop, 0f, 0f);
                    p.ForearmR = new Vector3(-24f * pop, 0f, 0f);
                    p.LegL = new Vector3(swing * 44f - pop * 14f, 0f, -4f);
                    p.LegR = new Vector3(swingOpp * 44f + pop * 8f, 0f, 4f);
                    p.ShinL = new Vector3(Mathf.Max(0f, swing) * 70f + pop * 26f, 0f, 0f);
                    p.ShinR = new Vector3(Mathf.Max(0f, swingOpp) * 70f + 8f, 0f, 0f);
                    p.Accessory = new Vector3(18f + pop * 12f, 0f, swing * 8f);
                    p.Beard = new Vector3(10f + pop * 8f, 0f, swing * 4f);
                    p.Hat = new Vector3(-8f - pop * 6f, 0f, swing * 5f);
                    p.Hotte = new Vector3(-5f, 0f, swing * 5f);
                    p.HairTail = new Vector3(16f + pop * 12f, 0f, swing * 10f);
                    p.Backpack = new Vector3(-4f, 0f, swing * 5f);
                    break;
                }
                case HeroAnimState.Captured:
                {
                    // Capture : mains en l'air qui tremblent, regard arrière,
                    // puis affaissement résigné.
                    float settle = Mathf.Clamp01((t - 0.55f) * 2.2f);
                    float tremble = Mathf.Sin(_globalTime * 40f) * (1f - settle * 0.7f);
                    p.HipsY = Mathf.Lerp(_hipsBasePos.y, 0.62f, settle);
                    p.Squash = 1f - settle * 0.08f + tremble * 0.012f;
                    p.Hips = new Vector3(Mathf.Lerp(-6f, 22f, settle), tremble * 3f, tremble * 2f);
                    p.Head = new Vector3(Mathf.Lerp(-8f, 20f, settle),
                        Mathf.Lerp(-58f, 0f, settle) + tremble * 6f, tremble * 4f);
                    p.ArmL = new Vector3(tremble * 12f, 0f, Mathf.Lerp(-152f, -64f, settle));
                    p.ArmR = new Vector3(-tremble * 12f, 0f, Mathf.Lerp(152f, 64f, settle));
                    p.ForearmL = new Vector3(-14f - settle * 30f, 0f, tremble * 10f);
                    p.ForearmR = new Vector3(-14f - settle * 30f, 0f, -tremble * 10f);
                    p.LegL = new Vector3(-8f - settle * 18f, 0f, -8f);
                    p.LegR = new Vector3(6f - settle * 12f, 0f, 8f);
                    p.ShinL = new Vector3(10f + settle * 38f, 0f, 0f);
                    p.ShinR = new Vector3(8f + settle * 30f, 0f, 0f);
                    p.Accessory = new Vector3(16f, 0f, tremble * 8f);
                    p.Beard = new Vector3(-6f - settle * 12f, 0f, tremble * 5f);
                    p.Hat = new Vector3(8f * settle, 0f, -12f * settle + tremble * 5f);
                    p.Hotte = new Vector3(10f * settle, 0f, tremble * 4f);
                    p.HairTail = new Vector3(14f, 0f, tremble * 10f);
                    p.Backpack = new Vector3(8f * settle, 0f, tremble * 4f);
                    break;
                }
                default: // Idle : respiration, transfert de poids, petit salut périodique
                {
                    float energy = _profile.IdleEnergy > 0.1f ? _profile.IdleEnergy : 1f;
                    float breathe = Mathf.Sin(_globalTime * 2.4f);
                    float sway = Mathf.Sin(_globalTime * 1.3f * energy) * energy;
                    // Salut : 1,6 s toutes les 4,5 s, avec petite anticipation.
                    float cycle = _globalTime % 4.5f;
                    float waveAmount = cycle < 1.6f ? Mathf.Sin(cycle / 1.6f * Mathf.PI) : 0f;
                    float waveSwing = Mathf.Sin(_globalTime * 11f) * 22f * waveAmount;
                    p.HipsY += breathe * 0.012f - waveAmount * 0.01f;
                    p.HipsX = sway * 0.018f;
                    p.Squash = 1f + breathe * 0.018f + waveAmount * 0.03f;
                    p.Hips = new Vector3(2f, sway * 4f, sway * 2.5f);
                    p.Head = new Vector3(-3f + breathe * 2f, sway * 9f + waveAmount * 6f, sway * 3f);
                    // Tap du pied impatient : rafale de 1,1 s toutes les
                    // 7,3 s (déphasée du salut), tibia + hanche + bras opposé.
                    float tapCycle = (_globalTime + 2.9f) % 7.3f;
                    float tapEnv = tapCycle < 1.1f
                        ? Mathf.Sin(tapCycle / 1.1f * Mathf.PI) : 0f;
                    float tap = Mathf.Abs(Mathf.Sin(_globalTime * 10.5f)) * tapEnv * energy;
                    p.HipsX += tap * 0.012f;
                    p.ArmL = new Vector3(sway * 5f - tap * 7f, 0f, -10f - breathe * 2f - tap * 5f);
                    p.ArmR = new Vector3(sway * -5f, 0f, Mathf.Lerp(10f + breathe * 2f, 152f, waveAmount));
                    p.ForearmL = new Vector3(-15f - tap * 16f, 0f, -tap * 8f);
                    p.ForearmR = new Vector3(-15f, 0f, waveSwing);
                    p.LegL = new Vector3(0f, 0f, -4f);
                    p.LegR = new Vector3(-tap * 7f, 0f, 4f + tap * 2f);
                    p.ShinL = new Vector3(3f, 0f, 0f);
                    p.ShinR = new Vector3(3f + tap * 20f, 0f, 0f);
                    p.Accessory = new Vector3(sway * 6f, 0f, sway * 5f);
                    p.Beard = new Vector3(breathe * 2.5f, 0f, sway * 2f);
                    p.Hat = new Vector3(breathe * 1.5f, 0f, sway * 2f);
                    p.Hotte = new Vector3(breathe * 1.5f, 0f, sway * 1.5f);
                    p.HairTail = new Vector3(sway * 7f, 0f, sway * 6f);
                    p.Backpack = new Vector3(breathe * 1.5f, 0f, sway * 1.5f);
                    break;
                }
            }
            // Follow-through générique : cheveux/sac suivent écharpe/hotte
            // quand la pose ne les a pas définis explicitement.
            if (p.HairTail == Vector3.zero) p.HairTail = p.Accessory * 1.05f;
            if (p.Backpack == Vector3.zero) p.Backpack = p.Hotte;
            return p;
        }

        // ---------- références hiérarchie + construction des effets ----------
        private void EnsureRefs()
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            if (_refsReady) return;
            _hips = FindDeep(transform, "Hips");
            if (_hips == null) return;
            _head = FindDeep(transform, "Head");
            _armL = FindDeep(transform, "ArmL");
            _armR = FindDeep(transform, "ArmR");
            _forearmL = FindDeep(transform, "ForearmL");
            _forearmR = FindDeep(transform, "ForearmR");
            _legL = FindDeep(transform, "LegL");
            _legR = FindDeep(transform, "LegR");
            _shinL = FindDeep(transform, "ShinL");
            _shinR = FindDeep(transform, "ShinR");
            // Nœuds follow-through : préférer le nœud ACTIF. Le vestiaire
            // masque la pièce de base puis pose un remplacement de même
            // nom (Hat/Scarf/Hotte...) plus loin dans la hiérarchie ;
            // FindDeep animait la pièce masquée et la pièce visible
            // restait rigide/désynchronisée de ses voisines.
            _accessory = FindDeepActive(transform, "Scarf");
            _accessoryIsScarf = _accessory != null;
            if (_accessory == null) _accessory = FindDeepActive(transform, "Accessory");
            _beard = FindDeepActive(transform, "Beard");
            _hat = FindDeepActive(transform, "Hat");
            _pompon = FindDeepActive(transform, "Pompon");
            _hotte = FindDeepActive(transform, "Hotte");
            _hairTail = FindDeepActive(transform, "HairTail");
            _backpack = FindDeepActive(transform, "Backpack");
            _scarfTailA = FindDeepActive(transform, "ScarfTailA");
            _scarfTailB = FindDeepActive(transform, "ScarfTailB");
            _browL = FindDeep(transform, "BrowL");
            _browR = FindDeep(transform, "BrowR");
            _mouth = FindDeep(transform, "Mouth");
            _mouthFear = FindDeep(transform, "MouthFear");
            _mouthJoy = FindDeep(transform, "MouthJoy");
            _mouthHurt = FindDeep(transform, "MouthHurt");
            if (_mouth != null)
            {
                for (int i = 0; i < _mouth.childCount; i++)
                {
                    Transform child = _mouth.GetChild(i);
                    if (child.name != "MouthFear" && child.name != "MouthJoy" && child.name != "MouthHurt")
                        _mouthBaseParts.Add(child);
                }
            }
            CollectCheeks(transform);
            if (_browL != null) { _browLBasePos = _browL.localPosition; _browLBaseRot = _browL.localRotation; }
            if (_browR != null) { _browRBasePos = _browR.localPosition; _browRBaseRot = _browR.localRotation; }
            if (_mouth != null) _mouthBaseScale = _mouth.localScale;
            _hipsBasePos = _hips.localPosition;
            if (_head != null)
            {
                _headBasePos = _head.localPosition;
                _headBaseScale = _head.localScale;
            }
            if (_accessory != null) _accessoryBaseRot = _accessory.localRotation;
            if (_beard != null) _beardBaseRot = _beard.localRotation;
            if (_hat != null) _hatBaseRot = _hat.localRotation;
            if (_hotte != null)
            {
                _hotteBaseRot = _hotte.localRotation;
                _hotteBasePos = _hotte.localPosition;
            }
            if (_pompon != null) _pomponBasePos = _pompon.localPosition;
            // Rotations de base réelles (avant : identity supposé pour
            // cheveux/sac, ce qui écrasait un éventuel pivot orienté).
            if (_hairTail != null) _hairBaseRot = _hairTail.localRotation;
            if (_backpack != null)
            {
                _backpackBaseRot = _backpack.localRotation;
                _backpackBasePos = _backpack.localPosition;
            }
            if (_scarfTailA != null) _scarfTailABaseRot = _scarfTailA.localRotation;
            if (_scarfTailB != null) _scarfTailBBaseRot = _scarfTailB.localRotation;
            _groundY = transform.position.y;
            _prevRootPos = transform.position;
            _hasPrevRootPos = true;

            // Poids réduits et volumes du torse inclus : écraser le seul
            // lathe Torso à poids 1 pendant que Belly/Chest/Trapezius,
            // décorations, boucle et ourlet restaient fixes ouvrait des
            // jours visibles en rotation. Même famille = même poids.
            AddSquashPart(FindDeep(transform, "Torso"), 0.55f);
            AddSquashPart(FindDeep(transform, "Belly"), 0.55f);
            AddSquashPart(FindDeep(transform, "Chest"), 0.55f);
            AddSquashPart(FindDeep(transform, "Trapezius"), 0.55f);
            AddSquashPart(FindDeep(transform, "CoatSkirt"), 0.40f);
            AddSquashPart(FindDeep(transform, "CoatHem"), 0.40f);
            AddSquashPart(FindDeep(transform, "Belt"), 0.45f);
            AddSquashPart(FindDeep(transform, "Buckle"), 0.45f);
            AddSquashPart(FindDeep(transform, "BuckleInner"), 0.45f);
            AddSquashPart(FindDeep(transform, "HoodieHem"), 0.45f);
            AddSquashPart(FindDeep(transform, "Pelvis"), 0.30f);

            CollectEyes(transform);
            BuildStars();
            BuildFx();
            _refsReady = true;
        }

        private void AddSquashPart(Transform part, float weight)
        {
            if (part == null) return;
            _squashParts.Add(part);
            _squashBaseScales.Add(part.localScale);
            _squashWeights.Add(weight);
        }

        private void CollectEyes(Transform root)
        {
            // V2.0 : l'œil entier (EyeL/EyeR) est écrasé par le
            // clignement/expression ; iris/pupille/reflets (Pupil/Glint)
            // portent le regard. Repli historique si pas de groupe.
            if (root.name == "EyeL" || root.name == "EyeR")
            {
                _eyes.Add(root);
                _eyeBaseScales.Add(root.localScale);
            }
            else if (root.name == "Pupil" || root.name == "Glint")
            {
                _lookParts.Add(root);
                _lookBasePos.Add(root.localPosition);
            }
            for (int i = 0; i < root.childCount; i++)
                CollectEyes(root.GetChild(i));
        }

        private void CollectCheeks(Transform root)
        {
            if (root.name == "Cheek")
            {
                _cheeks.Add(root);
                _cheekBaseScales.Add(root.localScale);
            }
            for (int i = 0; i < root.childCount; i++)
                CollectCheeks(root.GetChild(i));
        }

        private void BuildStars()
        {
            if (_stars != null) return;
            _stars = PrimitiveBuilder.Group(transform, "CrashStars", new Vector3(0f, 1.92f, 0f));
            Material gold = MaterialLibrary.GetGold(DesignSystem.PremiumGold, 0.9f);
            for (int i = 0; i < 3; i++)
            {
                float angle = i / 3f * Mathf.PI * 2f;
                PrimitiveBuilder.Star(_stars, "Star" + i,
                    new Vector3(Mathf.Cos(angle) * 0.34f, 0f, Mathf.Sin(angle) * 0.34f),
                    0.20f, gold, new Vector3(0f, -angle * Mathf.Rad2Deg, 0f));
            }
            _stars.gameObject.SetActive(false);
        }

        private void BuildFx()
        {
            // Ombre de contact (créée par HeroFactory ; repli si absente).
            _shadow = FindDeep(transform, "ContactShadow");
            if (_shadow == null)
            {
                GameObject go = PrimitiveBuilder.SoftDisc(transform, "ContactShadow",
                    new Vector3(0f, 0.02f, -0.02f), 0.54f, new Color(0.05f, 0.09f, 0.20f, 0.40f));
                go.transform.localScale = new Vector3(0.54f, 1f, 0.43f);
                _shadow = go.transform;
            }
            _shadowBaseScale = _shadow.localScale;
            _shadowRenderer = _shadow.GetComponent<Renderer>();

            // Neige soulevée : simulation monde (les flocons restent derrière),
            // émetteur aux pieds, débit piloté par l'état (UpdateSnowRate).
            _snow = BuildParticles("SnowSpray", new Vector3(0f, 0.07f, -0.18f),
                new Color(0.93f, 0.97f, 1f, 0.88f), 0.05f, 0.13f,
                0.45f, 0.80f, 0.55f, 0.85f, 240, 0.20f);
            ParticleSystem.VelocityOverLifetimeModule snowVel = _snow.velocityOverLifetime;
            snowVel.enabled = true;
            snowVel.space = ParticleSystemSimulationSpace.Local;
            UpdateSnowEmitter();

            // Étincelles (collecte or / bouclier cyan selon la couleur du burst) :
            // quasi sans gravité, couleur HDR pour un bloom léger.
            _sparkles = BuildParticles("Sparkles", new Vector3(0f, 1.05f, 0.05f),
                new Color(1.9f, 1.35f, 0.40f, 1f), 0.035f, 0.09f,
                0.35f, 0.65f, 1.75f, -0.06f, 160, 0.18f);

            // Anneau de bouclier : tore plat + 3 perles émissives qui orbitent.
            _shieldRing = PrimitiveBuilder.Group(transform, "ShieldRing", new Vector3(0f, 0.55f, 0f));
            Transform ringFlat = PrimitiveBuilder.Group(_shieldRing, "RingFlat",
                Vector3.zero, new Vector3(90f, 0f, 0f));
            GameObject ringMesh = PrimitiveBuilder.Torus(ringFlat, "RingMesh", Vector3.zero,
                0.62f, 0.035f,
                MaterialLibrary.GetTransparent(new Color(0.35f, 0.85f, 1f, 0.55f), 1.3f),
                Vector3.zero, false);
            _ringRenderer = ringMesh.GetComponent<Renderer>();
            if (_ringRenderer != null) _ringRenderer.receiveShadows = false;
            Material beadMat = MaterialLibrary.Get(DesignSystem.ElectricCyan, 1.7f);
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f;
                PrimitiveBuilder.Sphere(ringFlat, "RingBead",
                    new Vector3(Mathf.Cos(a) * 0.62f, Mathf.Sin(a) * 0.62f, 0f),
                    0.085f, beadMat, Vector3.zero, false);
            }
            _shieldRing.gameObject.SetActive(false);

            // Flash doux face caméra (collecte / bouclier), disque dégradé.
            GameObject flash = PrimitiveBuilder.SoftDisc(transform, "CollectFlash",
                new Vector3(0f, 1.05f, -0.05f), 0.55f, new Color(1f, 0.78f, 0.30f, 0f));
            flash.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            flash.transform.localScale = new Vector3(0.30f, 1f, 0.30f);
            _flash = flash.transform;
            _flashRenderer = flash.GetComponent<Renderer>();
            _flash.gameObject.SetActive(false);
        }

        private ParticleSystem BuildParticles(string name, Vector3 localPos, Color color,
            float sizeMin, float sizeMax, float lifeMin, float lifeMax,
            float startSpeed, float gravity, int maxParticles, float shapeRadius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSpeed = startSpeed;
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = shapeRadius;

            // Fondu alpha entrée/sortie + taille qui gonfle puis s'éteint.
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.15f),
                    new GradientAlphaKey(1f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                });
            ParticleSystem.ColorOverLifetimeModule colorModule = ps.colorOverLifetime;
            colorModule.enabled = true;
            colorModule.color = new ParticleSystem.MinMaxGradient(gradient);

            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.45f), new Keyframe(0.30f, 1f), new Keyframe(1f, 0.15f));
            ParticleSystem.SizeOverLifetimeModule sizeModule = ps.sizeOverLifetime;
            sizeModule.enabled = true;
            sizeModule.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = MaterialLibrary.GetParticle();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            ps.Play();
            return ps;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>Premier nœud ACTIF de ce nom (remplacements vestiaire),
        /// repli sur le premier nœud tout court s'il n'y en a aucun actif.</summary>
        private static Transform FindDeepActive(Transform root, string name)
        {
            Transform active = FindDeepActiveOnly(root, name);
            return active != null ? active : FindDeep(root, name);
        }

        private static Transform FindDeepActiveOnly(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name && root.gameObject.activeInHierarchy) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeepActiveOnly(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
