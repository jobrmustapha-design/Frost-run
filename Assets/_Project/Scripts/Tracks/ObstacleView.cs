using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Vue d'un obstacle FROST RUN : données gameplay + badge de lisibilité
    /// billboard (SAUTE / GLISSE / ESQUIVE / RAMPE), réduit par rapport à la
    /// 1.0.1 pour ne plus masquer le héros. Porte le Kind, la longueur Z
    /// (trains/wagons), la hauteur de toit courable et l'animation de
    /// roulement de la boule de neige géante.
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
        public string CauseFr = "";
        public string CauseEn = "";

        [HideInInspector] public Transform Badge;
        [HideInInspector] public TextMesh BadgeLabel;
        [HideInInspector] public Transform RollingVisual; // boule de neige

        private static Camera _sharedCamera;
        private Vector3 _badgeBaseScale = Vector3.one;
        private float _time;
        private bool _labelFitted;

        /// <summary>Obstacle plein long (train/wagon) : choc frontal grave.</summary>
        public bool IsLongFullBlock
        {
            get { return Kind == ObstacleKind.Wagon || Kind == ObstacleKind.ChristmasTrain; }
        }

        private void Start()
        {
            FitBadgeLabel();
            if (Badge != null) _badgeBaseScale = Badge.localScale;
        }

        private void OnEnable()
        {
            _time = 0f;
            FitBadgeLabel();
            if (Badge != null && _badgeBaseScale == Vector3.one)
                _badgeBaseScale = Badge.localScale;
        }

        /// <summary>Recale le texte du badge dans le panneau (mesh TextMesh prêt en Start).</summary>
        public void FitBadgeLabel()
        {
            if (_labelFitted || BadgeLabel == null) return;
            if (PrimitiveBuilder.FitLabel(BadgeLabel, 1.52f, 0.38f))
                _labelFitted = true;
        }

        public void SetBadgeVisible(bool visible)
        {
            if (Badge != null) Badge.gameObject.SetActive(visible);
        }

        /// <summary>Fait rouler la boule de neige (appelé par TrackManager).</summary>
        public void Roll(float distance)
        {
            if (RollingVisual == null) return;
            float radius = 0.95f;
            RollingVisual.Rotate(-distance / radius * Mathf.Rad2Deg, 0f, 0f, Space.Self);
        }

        private void LateUpdate()
        {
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
                distScale = Mathf.Clamp(dist / 18f, 1f, 1.45f);
            }
            Badge.localScale = _badgeBaseScale * (pulse * distScale);
        }
    }
}
