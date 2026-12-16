using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Vue d'un collectible FROST RUN : pièce étoile dorée, petit cadeau,
    /// cadeau doré, power-up. Tailles réduites (les cadeaux 1.0.1 masquaient
    /// Niko, anneaux roses énormes supprimés) : rotation/flottement discrets
    /// sur le nœud "Visual", halo seulement pour power-ups/cadeau doré.
    /// </summary>
    /// <summary>Animation du visuel selon la nature du collectible premium.</summary>
    public enum CollectibleSpinMode
    {
        Normal = 0, // pièce/cadeau/power-up : rotation Y + flottement
        Ring = 1,   // anneau boost : face au joueur, rotation Z lente, pulse
        Streak = 2  // étoile filante : pas de spin, traînée qui frémit
    }

    public class CollectibleView : MonoBehaviour
    {
        public CollectibleType Type;
        public PowerUpType PowerUp;              // ancien enum (compat)
        public FrostPowerUpType FrostPowerUp;    // nouveau catalogue
        public CollectibleSpinMode SpinMode;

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
                // "Visual" (types historiques) ou "V4PickupVisual"
                // (véhicules/pouvoirs V4 construits par
                // VehicleVisuals via CollectibleFactory) : sans ce
                // second nom, _visualBasePos était capturé sur la
                // racine et le reset pooling visait le mauvais nœud.
                Transform found = transform.Find("Visual");
                if (found == null) found = transform.Find("V4PickupVisual");
                Visual = found != null ? found : transform;
            }
            _visualBasePos = Visual.localPosition;
            if (Halo != null) _haloBaseScale = Halo.localScale;
            _phase = Mathf.Abs(transform.position.x * 3.7f + transform.position.z * 1.3f) % 6.28f;
        }

        private void OnEnable()
        {
            _collecting = false;
            _collectTime = 0f;
            _time = 0f;
            // Phase selon la position de spawn : pas de synchronisation visuelle.
            _phase = Mathf.Abs(transform.position.x * 3.7f + transform.position.z * 1.3f) % 6.28f;
            if (Visual != null)
            {
                Visual.localScale = Vector3.one;
                Visual.localPosition = _visualBasePos;
                Visual.localRotation = Quaternion.identity;
            }
            if (Halo != null) Halo.localScale = _haloBaseScale;
        }

        /// <summary>Animation de collecte : petit bond, rotation, disparition (pooling friendly).</summary>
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
            // Audit perf 5.0.1 : au-delà de 55 m, un collectible de
            // ~0,6 m fait quelques pixels dans le brouillard — spin,
            // bob et pulse y sont invisibles, mais coûtaient sin/
            // Quaternion/écritures Transform pour chaque item actif
            // (spawn horizon ~120 m, donc ~la moitié des items).
            // _time continue d'avancer : aucune discontinuité de
            // phase à l'entrée dans la zone animée. La collecte
            // (proche joueur) n'est jamais concernée.
            if (!_collecting && transform.position.z > 55f) return;

            if (_collecting)
            {
                _collectTime += dt;
                float k = Mathf.Clamp01(_collectTime / 0.28f);
                float scale = 1f + Mathf.Sin(k * Mathf.PI) * 0.45f - k * 0.95f;
                Visual.localScale = Vector3.one * Mathf.Max(0.01f, scale);
                Vector3 pos = _visualBasePos;
                pos.y += k * 0.65f;
                Visual.localPosition = pos;
                Visual.localRotation = Quaternion.Euler(0f, _collectTime * 720f, 0f);
                if (Halo != null) Halo.localScale = _haloBaseScale * (1f - k);
                if (k >= 1f) gameObject.SetActive(false);
                return;
            }

            if (SpinMode == CollectibleSpinMode.Ring)
            {
                // Anneau boost : il reste face au joueur, tourne lentement
                // sur lui-même et pulse pour appeler la trajectoire.
                Visual.localRotation = Quaternion.Euler(0f, 0f, _time * 55f);
                float ringPulse = 1f + Mathf.Sin(_time * 6f + _phase) * 0.07f;
                Visual.localScale = new Vector3(ringPulse, ringPulse, 1f);
                Vector3 rp = _visualBasePos;
                rp.y += Mathf.Sin(_time * 2.6f + _phase) * 0.05f;
                Visual.localPosition = rp;
            }
            else if (SpinMode == CollectibleSpinMode.Streak)
            {
                // Étoile filante : orientation fixe (traînée en arrière),
                // frémissement d'échelle seulement.
                float flicker = 1f + Mathf.Sin(_time * 18f + _phase) * 0.10f;
                Visual.localScale = new Vector3(flicker, flicker, 1f);
                Visual.localPosition = _visualBasePos;
            }
            else
            {
                // Pièce étoile : flip rapide lisible ; cadeau : rotation lente ;
                // power-up : rotation + flottement marqué.
                float spinSpeed = Type == CollectibleType.Star ? 210f
                    : Type == CollectibleType.PowerUp ? 100f : 85f;
                float bobAmp = Type == CollectibleType.PowerUp ? 0.11f
                    : Type == CollectibleType.Star ? 0.045f : 0.06f;
                Visual.localRotation = Quaternion.Euler(0f, _phase * 57.3f + _time * spinSpeed, 0f);
                Vector3 p = _visualBasePos;
                p.y += Mathf.Sin(_time * 3.4f + _phase) * bobAmp;
                Visual.localPosition = p;
            }

            if (Halo != null)
            {
                float pulse = 1f + Mathf.Sin(_time * 5f + _phase) * 0.12f;
                Halo.localScale = _haloBaseScale * pulse;
            }
        }
    }
}
