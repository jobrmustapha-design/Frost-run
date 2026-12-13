using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Vue d'un obstacle : données gameplay + badge de lisibilité billboard
    /// (exigence Mustapha : SAUTE / GLISSE / ESQUIVE / RAMPE toujours lisible).
    /// </summary>
    public class ObstacleView : MonoBehaviour
    {
        public int Lane;                 // -1, 0, +1
        public ObstacleAction Action;
        public string CauseFr = "";
        public string CauseEn = "";

        [HideInInspector] public Transform Badge;
        [HideInInspector] public TextMesh BadgeLabel;

        private Camera _camera;
        private Vector3 _badgeBaseScale = Vector3.one;
        private float _time;
        private bool _labelFitted;

        private void Start()
        {
            FitBadgeLabel();
            if (Badge != null) _badgeBaseScale = Badge.localScale;
        }

        private void OnEnable()
        {
            _time = 0f;
            FitBadgeLabel();
        }

        /// <summary>Recale le texte du badge dans le panneau (mesh TextMesh prêt en Start).</summary>
        public void FitBadgeLabel()
        {
            if (_labelFitted || BadgeLabel == null) return;
            if (PrimitiveBuilder.FitLabel(BadgeLabel, 2.02f, 0.50f))
                _labelFitted = true;
        }

        private void LateUpdate()
        {
            if (Badge == null) return;
            if (_camera == null) _camera = Camera.main;
            if (_camera != null)
            {
                // Billboard : le panneau fait face à la caméra, texte jamais miroir.
                Badge.rotation = _camera.transform.rotation;
            }
            // Léger battement + échelle selon la distance : lisible dès l'apparition au loin.
            _time += Time.deltaTime;
            float pulse = 1f + Mathf.Sin(_time * 4.5f) * 0.035f;
            float distScale = 1f;
            if (_camera != null)
            {
                float dist = Vector3.Distance(_camera.transform.position, Badge.position);
                distScale = Mathf.Clamp(dist / 16f, 1f, 1.65f);
            }
            Badge.localScale = _badgeBaseScale * (pulse * distScale);
        }
    }
}
