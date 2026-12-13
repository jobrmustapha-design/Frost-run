using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Vue d'un collectible : rotation + flottement sur le nœud "Visual"
    /// (la racine reste libre pour le gameplay / pooling).
    /// </summary>
    public class CollectibleView : MonoBehaviour
    {
        public CollectibleType Type;
        public PowerUpType PowerUp;

        [HideInInspector] public Transform Visual;
        [HideInInspector] public Transform Halo;

        private float _time;
        private float _phase;
        private bool _collecting;
        private float _collectTime;
        private Vector3 _visualBasePos;
        private Vector3 _haloBaseScale = Vector3.one;

        private void Awake()
        {
            if (Visual == null)
            {
                Transform found = transform.Find("Visual");
                Visual = found != null ? found : transform;
            }
            _visualBasePos = Visual.localPosition;
            if (Halo != null) _haloBaseScale = Halo.localScale;
            // Phase pseudo-aléatoire stable selon la position : pas de synchronisation visuelle.
            _phase = Mathf.Abs(transform.position.x * 3.7f + transform.position.z * 1.3f) % 6.28f;
        }

        private void OnEnable()
        {
            _collecting = false;
            _collectTime = 0f;
            if (Visual != null)
            {
                Visual.localScale = Vector3.one;
                Visual.localPosition = _visualBasePos;
            }
        }

        /// <summary>Animation de collecte : bond, rotation rapide, disparition (pooling friendly).</summary>
        public void PlayCollect()
        {
            if (_collecting) return;
            _collecting = true;
            _collectTime = 0f;
        }

        public bool IsCollecting { get { return _collecting; } }

        private void Update()
        {
            if (Visual == null) return;
            float dt = Time.deltaTime;
            _time += dt;

            if (_collecting)
            {
                _collectTime += dt;
                float k = Mathf.Clamp01(_collectTime / 0.35f);
                float scale = 1f + Mathf.Sin(k * Mathf.PI) * 0.7f - k * 0.9f;
                Visual.localScale = Vector3.one * Mathf.Max(0.01f, scale);
                Vector3 pos = _visualBasePos;
                pos.y += k * 0.9f;
                Visual.localPosition = pos;
                Visual.localRotation = Quaternion.Euler(0f, _collectTime * 900f, 0f);
                if (k >= 1f) gameObject.SetActive(false);
                return;
            }

            float spinSpeed = Type == CollectibleType.Star ? 160f
                : Type == CollectibleType.PowerUp ? 90f : 110f;
            float bobAmp = Type == CollectibleType.PowerUp ? 0.13f : 0.08f;
            Visual.localRotation = Quaternion.Euler(0f, _phase * 57.3f + _time * spinSpeed, 0f);
            Vector3 p = _visualBasePos;
            p.y += Mathf.Sin(_time * 3.2f + _phase) * bobAmp;
            Visual.localPosition = p;

            if (Halo != null)
            {
                float pulse = 1f + Mathf.Sin(_time * 5f + _phase) * 0.18f;
                Halo.localScale = _haloBaseScale * pulse;
                // Le halo reste face caméra (plan XY) malgré la rotation du visuel :
                // il est enfant de la racine, pas de Visual, donc rien à compenser.
            }
        }
    }
}
