using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PereNoelDash
{
    /// <summary>
    /// Culling de décor générique (tous circuits/zones, V2.0) : un état
    /// par décor poolé, appliqué selon la distance du centre du segment.
    /// Paliers, du plus lointain au plus proche :
    ///  - décor entier masqué quand son bord avant est au-delà du
    ///    brouillard (fogEnd + marge, plafonné par la qualité adaptative) ;
    ///  - arrière-plan « MergedFar_ » masqué au-delà de FarCullDistance ;
    ///  - particules : émission pleine &lt; 35 m, moitié &lt; 55 m, coupée
    ///    au-delà, le tout multiplié par le budget particules adaptatif ;
    ///  - ombres coupées au-delà de ShadowCullDistance, modes d'origine
    ///    restaurés exactement au retour (cache à la construction).
    /// Aucune allocation par frame : les tableaux sont cachés une fois
    /// par décor, seuls les changements de palier touchent les renderers.
    /// Consommé par SegmentSpawner (décors de circuit) et
    /// EnvironmentDirector (décors de zone).
    /// </summary>
    public class DecorCullingState
    {
        // Débit d'origine par système de particules, capturé à la
        // première rencontre : un décor poolé revient avec un débit
        // déjà réduit par le culling, il ne faut pas le prendre pour base.
        private static readonly Dictionary<int, float> ParticleBaseRates =
            new Dictionary<int, float>();
        // Même principe pour les modes d'ombre d'origine.
        private static readonly Dictionary<int, ShadowCastingMode> ShadowBaseModes =
            new Dictionary<int, ShadowCastingMode>();

        private Renderer[] _all;
        private Renderer[] _far;
        private Renderer[] _detail;
        private ShadowCastingMode[] _shadowModes;
        private ParticleSystem[] _particles;
        private float[] _particleBaseRates;

        private bool _decorVisible = true;
        private bool _farVisible = true;
        private bool _detailVisible = true;
        private bool _shadowsOn = true;
        private float _particleScale = -1f;

        public int RendererCount { get { return _all != null ? _all.Length : 0; } }

        public void Cache(GameObject decor)
        {
            _decorVisible = true;
            _farVisible = true;
            _detailVisible = true;
            _shadowsOn = true;
            _particleScale = -1f;
            if (decor == null)
            {
                _all = null;
                _far = null;
                _detail = null;
                _particles = null;
                return;
            }
            _all = decor.GetComponentsInChildren<Renderer>(true);
            _shadowModes = new ShadowCastingMode[_all.Length];
            var far = new List<Renderer>();
            var detail = new List<Renderer>();
            for (int i = 0; i < _all.Length; i++)
            {
                int id = _all[i].GetInstanceID();
                ShadowCastingMode mode;
                if (!ShadowBaseModes.TryGetValue(id, out mode))
                {
                    mode = _all[i].shadowCastingMode;
                    ShadowBaseModes[id] = mode;
                }
                _shadowModes[i] = mode;
                if (_all[i].name.StartsWith("MergedFar_")) far.Add(_all[i]);
                else if (_all[i].name.StartsWith("MergedDetail_"))
                    detail.Add(_all[i]);
            }
            _far = far.ToArray();
            _detail = detail.ToArray();

            _particles = decor.GetComponentsInChildren<ParticleSystem>(true);
            _particleBaseRates = new float[_particles.Length];
            for (int i = 0; i < _particles.Length; i++)
            {
                int id = _particles[i].GetInstanceID();
                float baseRate;
                if (!ParticleBaseRates.TryGetValue(id, out baseRate))
                {
                    baseRate = _particles[i].emission.rateOverTime.constant;
                    ParticleBaseRates[id] = baseRate;
                }
                _particleBaseRates[i] = baseRate;
            }

            // Un décor poolé peut revenir masqué/coupé par le culling
            // d'un slot précédent : restaurer l'état plein, Apply()
            // réappliquera les paliers pour la nouvelle position.
            for (int i = 0; i < _all.Length; i++)
                if (_all[i] != null) _all[i].enabled = true;
        }

        /// <summary>Applique les paliers pour un centre de segment à
        /// centerZ (joueur à z≈0, caméra à z≈-6).</summary>
        public void Apply(float centerZ)
        {
            if (_all == null) return;

            float fogEnd = RenderSettings.fog
                ? RenderSettings.fogEndDistance : 120f;
            float decorLimit = Mathf.Min(fogEnd,
                AdaptiveQuality.CullDistance);
            bool decorVisible = centerZ < decorLimit;
            if (decorVisible != _decorVisible)
            {
                _decorVisible = decorVisible;
                for (int i = 0; i < _all.Length; i++)
                    if (_all[i] != null) _all[i].enabled = decorVisible;
                if (!decorVisible)
                {
                    _farVisible = false;
                    _detailVisible = false;
                    SetParticleScale(0f);
                    return;
                }
                // Retour visible : réappliquer les sous-paliers.
                _farVisible = !_farVisible;
                _detailVisible = !_detailVisible;
                _particleScale = -1f;
            }
            if (!decorVisible) return;

            bool farVisible = centerZ < AdaptiveQuality.FarCullDistance;
            if (farVisible != _farVisible && _far != null)
            {
                _farVisible = farVisible;
                for (int i = 0; i < _far.Length; i++)
                    if (_far[i] != null) _far[i].enabled = farVisible;
            }

            bool detailVisible = centerZ < 42f;
            if (detailVisible != _detailVisible && _detail != null)
            {
                _detailVisible = detailVisible;
                for (int i = 0; i < _detail.Length; i++)
                    if (_detail[i] != null) _detail[i].enabled = detailVisible;
            }

            bool shadowsOn = centerZ < AdaptiveQuality.ShadowCullDistance;
            if (shadowsOn != _shadowsOn)
            {
                _shadowsOn = shadowsOn;
                for (int i = 0; i < _all.Length; i++)
                {
                    if (_all[i] == null) continue;
                    _all[i].shadowCastingMode = shadowsOn
                        ? _shadowModes[i] : ShadowCastingMode.Off;
                }
            }

            float distanceScale = centerZ < 35f ? 1f
                : centerZ < 55f ? 0.5f : 0f;
            float particleScale = distanceScale * AdaptiveQuality.ParticleScale;
            // Quantifier pour ne toucher l'émission qu'aux changements.
            particleScale = Mathf.Round(particleScale * 20f) / 20f;
            if (Mathf.Abs(particleScale - _particleScale) > 0.001f)
                SetParticleScale(particleScale);
        }

        private void SetParticleScale(float scale)
        {
            _particleScale = scale;
            if (_particles == null) return;
            for (int i = 0; i < _particles.Length; i++)
            {
                if (_particles[i] == null) continue;
                ParticleSystem.EmissionModule emission = _particles[i].emission;
                emission.rateOverTime = _particleBaseRates[i] * scale;
            }
        }
    }
}
