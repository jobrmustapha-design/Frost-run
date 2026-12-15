using System;
using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Vue d'un obstacle FROST RUN : données gameplay + badge tutoriel
    /// billboard (↑ SAUTE / ↓ GLISSE / ←→ GLISSE), affiché uniquement
    /// sur les 3 obstacles d'enseignement du tout début de course
    /// (TutorialBadgeLogic, décidé par TrackManager au spawn) puis
    /// plus jamais pendant la course, trains inclus. Porte le Kind,
    /// la longueur Z
    /// (trains/wagons), la hauteur de toit courable et l'animation de
    /// roulement de la boule de neige géante.
    ///
    /// PASSE PREMIUM — mouvements (ObstacleMotion, assignés par TrackPlanner,
    /// reliés par le directeur PowerUpManager via ApplyMotion) :
    ///  - IncomingTrain : train qui ARRIVE face au joueur. Sa position est
    ///    pilotée en distance de course : frontZ = (ArrivalDistance -
    ///    TrackDistance) * Ratio. Le front croise donc le joueur exactement
    ///    à la distance validée par le planificateur, mais le rapprochement
    ///    visuel est Ratio fois plus rapide que le défilement (vitesse
    ///    propre du train). Avertissement (gyrophare + événement klaxon)
    ///    dès frontZ &lt; 72 m.
    ///  - LateralSlide : bonhomme qui glisse de la voie voisine libre dans
    ///    sa voie de collision, en place dès z = 22 m ; le badge reste sur
    ///    la voie de destination.
    ///  - Oscillate / BobbingArch / RollingWeave : balancement dans la voie,
    ///    fonction déterministe de z (pause-safe, zéro allocation).
    /// Registre statique ActiveViews : le directeur y relie les descripteurs
    /// du planificateur sans FindObjects ni allocation par frame.
    /// </summary>
    public class ObstacleView : MonoBehaviour
    {
        public int Lane;                 // -1, 0, +1
        public ObstacleAction Action;
        public ObstacleKind Kind;
        public float Length = 1f;        // emprise en Z
        public float TopY;               // hauteur du toit (train/wagon), sinon 0
        public bool HasRamp;             // train avec rampe d'accès au toit
        public bool OnRoof;              // obstacle posé sur un toit de train
        /// <summary>Distance absolue du front (liaison descripteur exacte).</summary>
        public float FrontDistance = float.MaxValue;
        public string CauseFr = "";
        public string CauseEn = "";

        // ---- Mouvement premium (relié par PowerUpManager) ----
        public ObstacleMotion Motion { get; private set; }
        public bool Golden { get; private set; }
        public bool MotionBound { get; private set; }
        /// <summary>Train arrivant : distance d'arrivée du front (collision).</summary>
        public float ArrivalDistance { get { return _arrivalDistance; } }
        /// <summary>Train arrivant : rapprochement visuel / défilement.</summary>
        public float MotionRatio { get { return _motionRatio; } }
        [HideInInspector] public float BindAge; // temps depuis le spawn sans liaison

        [HideInInspector] public Transform Badge;
        [HideInInspector] public TextMesh BadgeLabel;
        [HideInInspector] public Transform RollingVisual; // boule de neige
        [HideInInspector] public Transform WarningVisual; // gyrophare train arrivant
        [HideInInspector] public Transform GoldenVisual;  // garniture train doré
        [HideInInspector] public Transform SlideTrailVisual; // neige du bonhomme glissant

        /// <summary>Toutes les vues actives (registre du directeur, zéro alloc).</summary>
        public static readonly List<ObstacleView> ActiveViews = new List<ObstacleView>(64);

        /// <summary>Train arrivant à 72 m : klaxon + annonce HUD (directeur).</summary>
        public static event Action<ObstacleView> OnIncomingWarning;
        /// <summary>Front du train arrivant au niveau du joueur (récompense dorée).</summary>
        public static event Action<ObstacleView> OnIncomingCrossed;

        private static Camera _sharedCamera;
        private Vector3 _badgeBaseScale = Vector3.one;
        private bool _badgeScaleCaptured;
        private Vector3 _badgeBaseLocalPos;
        private bool _badgeBaseCaptured;
        private float _time;
        private bool _labelFitted;

        private float _motionRatio = 1f;
        private float _motionAmplitude;
        private float _motionPhase;
        private int _sourceLane;
        private float _arrivalDistance;
        private bool _warned;
        private bool _crossed;

        /// <summary>Obstacle plein long (train/wagon) : choc frontal grave.</summary>
        public bool IsLongFullBlock
        {
            get { return Kind == ObstacleKind.Wagon || Kind == ObstacleKind.ChristmasTrain; }
        }

        private void Start()
        {
            FitBadgeLabel();
            CaptureBadgeScale();
        }

        private void CaptureBadgeScale()
        {
            if (Badge == null || _badgeScaleCaptured) return;
            _badgeBaseScale = Badge.localScale;
            _badgeScaleCaptured = true;
        }

        private void OnEnable()
        {
            _time = 0f;
            // Pooling : un objet recyclé repart toujours badge masqué.
            // Seul TrackManager peut le rallumer, au spawn, pour un
            // des 3 obstacles tutoriel de début de course.
            SetBadgeVisible(false);
            FitBadgeLabel();
            CaptureBadgeScale();
            ClearMotion();
            if (!ActiveViews.Contains(this)) ActiveViews.Add(this);
        }

        private void OnDisable()
        {
            ActiveViews.Remove(this);
            ClearMotion();
        }

        /// <summary>Réinitialise le mouvement (pooling : aucun état résiduel).</summary>
        public void ClearMotion()
        {
            Motion = ObstacleMotion.None;
            Golden = false;
            MotionBound = false;
            FrontDistance = float.MaxValue;
            BindAge = 0f;
            _warned = false;
            _crossed = false;
            if (WarningVisual != null) WarningVisual.gameObject.SetActive(false);
            if (GoldenVisual != null) GoldenVisual.gameObject.SetActive(false);
            if (SlideTrailVisual != null) SlideTrailVisual.gameObject.SetActive(false);
            if (Badge != null && _badgeBaseCaptured)
                Badge.localPosition = _badgeBaseLocalPos;
            transform.rotation = Quaternion.identity;
        }

        /// <summary>
        /// Relie le descripteur du planificateur à cette vue spawnée.
        /// badgeText : libellé d'avertissement localisé (train arrivant).
        /// </summary>
        public void ApplyMotion(MotionDescriptor descriptor, string badgeText)
        {
            Motion = descriptor.Motion;
            Golden = descriptor.Golden;
            MotionBound = true;
            _motionRatio = Mathf.Max(1f, descriptor.Ratio);
            _motionAmplitude = descriptor.Amplitude;
            _motionPhase = descriptor.Phase;
            _sourceLane = descriptor.SourceLane;
            _arrivalDistance = descriptor.BeatDistance;
            _warned = false;
            _crossed = false;
            if (GoldenVisual != null) GoldenVisual.gameObject.SetActive(Golden);
            if (WarningVisual != null)
                WarningVisual.gameObject.SetActive(Motion == ObstacleMotion.IncomingTrain);
            // Hors tutoriel de début de course, aucun texte sur
            // l'obstacle : le libellé « TRAIN ! » n'est posé que si
            // le badge est affiché (jamais le cas pour un train,
            // qui arrive après les 3 rangées tutoriel ; l'avertissement
            // passe par le gyrophare + klaxon + HUD).
            if (Motion == ObstacleMotion.IncomingTrain && BadgeShown &&
                BadgeLabel != null && !string.IsNullOrEmpty(badgeText))
            {
                BadgeLabel.text = badgeText;
                _labelFitted = false;
                FitBadgeLabel();
            }
        }

        /// <summary>Aucun descripteur pour cette vue : obstacle statique.</summary>
        public void MarkStatic()
        {
            MotionBound = true;
            Motion = ObstacleMotion.None;
            // Le texte du badge vient d'être reposé par TrackManager après
            // le spawn poolé : on recale l'échelle (ex. après un TRAIN !).
            _labelFitted = false;
            FitBadgeLabel();
        }

        /// <summary>Recale le texte du badge dans le panneau (mesh TextMesh prêt en Start).</summary>
        public void FitBadgeLabel()
        {
            if (_labelFitted || BadgeLabel == null) return;
            if (PrimitiveBuilder.FitLabel(BadgeLabel, 1.52f, 0.38f))
                _labelFitted = true;
        }

        /// <summary>Badge tutoriel affiché ? (décidé par TrackManager
        /// au spawn, faux par défaut et après recyclage pool).</summary>
        public bool BadgeShown { get; private set; }

        public void SetBadgeVisible(bool visible)
        {
            BadgeShown = visible;
            if (Badge != null) Badge.gameObject.SetActive(visible);
        }

        /// <summary>Fait rouler la boule de neige (appelé par TrackManager).</summary>
        public void Roll(float distance)
        {
            if (RollingVisual == null) return;
            float radius = 0.95f;
            RollingVisual.Rotate(-distance / radius * Mathf.Rad2Deg, 0f, 0f, Space.Self);
        }

        /// <summary>
        /// Synchronise la position de mouvement AVANT les collisions
        /// (revue M2, ordre d'exécution) : TrackManager appelle ceci à
        /// chaque sous-pas après avoir déplacé le monde, avant support
        /// et AABB. Avant, UpdateMotion vivait dans LateUpdate : la
        /// collision lisait le x de la frame précédente (bonhomme
        /// glissant, oscillation, serpentin) et le visuel du train
        /// arrivant retardait d'une frame sur sa boîte logique.
        /// </summary>
        public void SyncMotionBeforeCollision()
        {
            if (Motion != ObstacleMotion.None) UpdateMotion();
        }

        private void LateUpdate()
        {
            if (Badge != null && !_badgeBaseCaptured)
            {
                _badgeBaseLocalPos = Badge.localPosition;
                _badgeBaseCaptured = true;
            }
            // Mouvement déjà synchronisé par TrackManager avant les
            // collisions ; LateUpdate ne gère plus que le badge.

            CaptureBadgeScale();
            if (Badge == null || !Badge.gameObject.activeSelf) return;
            // Au-delà de 70 m le badge est illisible et coûte un billboard :
            // on le laisse fixe (il réapparaîtra en approchant).
            float z = transform.position.z;
            if (z > 72f || z < -6f) return;

            if (_sharedCamera == null) _sharedCamera = Camera.main;
            if (_sharedCamera != null)
                Badge.rotation = _sharedCamera.transform.rotation;

            _time += Time.deltaTime;
            float pulse = 1f + Mathf.Sin(_time * 4.5f) * 0.03f;
            float distScale = 1f;
            if (_sharedCamera != null)
            {
                float dist = Vector3.Distance(_sharedCamera.transform.position, Badge.position);
                distScale = Mathf.Clamp(dist / 20f, 1f, 1.28f);
            }
            Badge.localScale = _badgeBaseScale * (pulse * distScale);
        }

        private void UpdateMotion()
        {
            Vector3 pos = transform.position;
            float baseX = TrackLayout.LaneX(Lane);

            switch (Motion)
            {
                case ObstacleMotion.IncomingTrain:
                {
                    GameManager gm = GameManager.Instance;
                    if (gm == null || gm.Track == null || gm.State != GameState.Playing)
                        return;
                    float remaining = _arrivalDistance - gm.Track.TrackDistance;
                    float frontZ = remaining * _motionRatio;
                    pos.x = baseX;
                    pos.z = frontZ + Length * 0.5f;
                    transform.position = pos;

                    if (!_warned && frontZ < 72f)
                    {
                        _warned = true;
                        if (OnIncomingWarning != null) OnIncomingWarning.Invoke(this);
                    }
                    if (!_crossed && frontZ <= 0f)
                    {
                        _crossed = true;
                        if (OnIncomingCrossed != null) OnIncomingCrossed.Invoke(this);
                    }
                    // Gyrophare : clignotement rapide pendant l'approche.
                    if (WarningVisual != null && _warned)
                    {
                        float flash = 0.75f + Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.55f;
                        WarningVisual.localScale = new Vector3(flash, flash, flash);
                    }
                    if (GoldenVisual != null && Golden)
                    {
                        float glow = 1f + Mathf.Sin(Time.time * 3.2f) * 0.03f;
                        GoldenVisual.localScale = new Vector3(glow, glow, glow);
                    }
                    break;
                }
                case ObstacleMotion.LateralSlide:
                {
                    // Glisse de la voie source (libre) vers la voie de
                    // collision entre z = 48 et z = 22, puis petit dandinement.
                    float t = Mathf.Clamp01((48f - pos.z) / 26f);
                    float eased = t * t * (3f - 2f * t);
                    float fromX = TrackLayout.LaneX(_sourceLane);
                    float x = Mathf.Lerp(fromX, baseX, eased);
                    if (t >= 1f) x += Mathf.Sin(pos.z * 0.9f + _motionPhase) * 0.16f;
                    pos.x = x;
                    transform.position = pos;
                    transform.rotation = Quaternion.Euler(0f, 0f,
                        Mathf.Sin(eased * Mathf.PI) * (_sourceLane < Lane ? -9f : 9f));
                    // Le badge reste au-dessus de la voie de destination.
                    if (Badge != null && _badgeBaseCaptured)
                    {
                        Vector3 badgePos = _badgeBaseLocalPos;
                        badgePos.x += baseX - x;
                        Badge.localPosition = badgePos;
                    }
                    if (SlideTrailVisual != null)
                    {
                        bool sliding = t > 0.02f && t < 1f;
                        if (SlideTrailVisual.gameObject.activeSelf != sliding)
                            SlideTrailVisual.gameObject.SetActive(sliding);
                        if (sliding)
                        {
                            Vector3 trailPos = SlideTrailVisual.localPosition;
                            trailPos.x = (_sourceLane < Lane ? -0.75f : 0.75f);
                            SlideTrailVisual.localPosition = trailPos;
                        }
                    }
                    break;
                }
                case ObstacleMotion.Oscillate:
                {
                    float sway = Mathf.Sin(pos.z * 0.42f + _motionPhase) * _motionAmplitude;
                    pos.x = baseX + sway;
                    transform.position = pos;
                    transform.rotation = Quaternion.Euler(0f, 0f,
                        Mathf.Sin(pos.z * 0.42f + _motionPhase) * 6f);
                    break;
                }
                case ObstacleMotion.BobbingArch:
                {
                    // Arche qui respire : le bas reste à hauteur de tête,
                    // la glissade reste toujours requise et lisible.
                    pos.x = baseX + Mathf.Sin(pos.z * 0.38f + _motionPhase) * 0.22f;
                    pos.y = (OnRoof ? TrackPlanner.TrainRoofHeight : 0f) +
                        Mathf.Sin(pos.z * 0.55f + _motionPhase) * _motionAmplitude;
                    transform.position = pos;
                    break;
                }
                case ObstacleMotion.RollingWeave:
                {
                    // Boule qui serpente dans sa voie (Ø 1,9 : elle bloque
                    // toujours visuellement la voie de collision).
                    pos.x = baseX + Mathf.Sin(pos.z * 0.30f + _motionPhase) * _motionAmplitude;
                    transform.position = pos;
                    break;
                }
            }
        }
    }
}
