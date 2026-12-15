using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>Modes d'animation procédurale du décor (aucun Animator Unity requis).</summary>
    public enum EnvironmentAnimMode
    {
        SwayZ,        // bannières, panneaux : balancement latéral doux
        SwayX,        // guirlandes suspendues : balancement avant/arrière
        BobY,         // cristaux, étoiles : flottement vertical
        SpinY,        // étoiles de sapin, orbes : rotation lente
        PulseScale,   // halos : respiration d'échelle
        WaveArm,      // bras de bonhomme de neige : salut
        ClockMinute,  // aiguille des minutes (gare)
        ClockHour,    // aiguille des heures (gare)
        TrainBob,     // wagon décoratif : léger tangage sur rails
        DeerHead,     // tête de cerf : hochement
    }

    /// <summary>
    /// Animateur de décor par segment : bannières qui ondulent, cristaux
    /// qui flottent, halos qui respirent, horloge de gare qui tourne,
    /// bonhomme qui salue… Enregistré à la construction du segment par
    /// TrackEnvironmentFactory (Register), il ne fait AUCUNE allocation
    /// par frame (tableaux pré-dimensionnés, structs). Les objets animés
    /// portent le préfixe « Anim_ » et sont exclus de la fusion statique.
    /// Les guirlandes pulsantes passent par MaterialLibrary.TickPulsing
    /// (matériaux partagés, un seul appel par frame depuis le directeur).
    /// </summary>
    public class EnvironmentAnimator : MonoBehaviour
    {
        private struct Item
        {
            public Transform Target;
            public Vector3 BasePosition;
            public Quaternion BaseRotation;
            public Vector3 BaseScale;
            public EnvironmentAnimMode Mode;
            public float Phase;
            public float Amplitude;
            public float Speed;
        }

        private readonly List<Item> _items = new List<Item>(16);
        private Item[] _frozen;
        private bool _sealed;

        /// <summary>Enregistre un objet à animer. À appeler pendant la construction.</summary>
        public void Register(Transform target, EnvironmentAnimMode mode,
            float phase = 0f, float amplitude = 1f, float speed = 1f)
        {
            if (target == null || _sealed) return;
            _items.Add(new Item
            {
                Target = target,
                BasePosition = target.localPosition,
                BaseRotation = target.localRotation,
                BaseScale = target.localScale,
                Mode = mode,
                Phase = phase,
                Amplitude = amplitude,
                Speed = speed,
            });
        }

        /// <summary>Scelle la liste (après construction) : tableau fixe, zéro allocation.</summary>
        public void Seal()
        {
            _frozen = _items.ToArray();
            _items.Clear();
            _items.TrimExcess();
            _sealed = true;
        }

        public int AnimatedCount { get { return _frozen != null ? _frozen.Length : _items.Count; } }

        private void LateUpdate()
        {
            if (_frozen == null || _frozen.Length == 0) return;
            // Audit perf 5.0.1 : segment centré au-delà de 68 m =
            // décor détail déjà masqué (> 42 m), far coupé à 72 m,
            // brouillard > 50 % : balancements/pulses invisibles.
            // 3 des 7 segments poolés sont dans ce cas en permanence.
            // Les modes sont fonction de Time.time : reprise sans
            // discontinuité quand le segment approche.
            if (transform.position.z > 68f) return;
            float time = Time.time;
            for (int i = 0; i < _frozen.Length; i++)
            {
                Item item = _frozen[i];
                if (item.Target == null) continue;
                float t = time * item.Speed + item.Phase;
                switch (item.Mode)
                {
                    case EnvironmentAnimMode.SwayZ:
                        item.Target.localRotation = item.BaseRotation *
                            Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.7f) * 5.5f * item.Amplitude);
                        break;
                    case EnvironmentAnimMode.SwayX:
                        item.Target.localRotation = item.BaseRotation *
                            Quaternion.Euler(Mathf.Sin(t * 1.45f) * 4.5f * item.Amplitude, 0f,
                                Mathf.Sin(t * 0.9f) * 2.0f * item.Amplitude);
                        break;
                    case EnvironmentAnimMode.BobY:
                        item.Target.localPosition = item.BasePosition +
                            new Vector3(0f, Mathf.Sin(t * 1.9f) * 0.09f * item.Amplitude, 0f);
                        item.Target.localRotation = item.BaseRotation *
                            Quaternion.Euler(0f, Mathf.Sin(t * 0.8f) * 14f * item.Amplitude, 0f);
                        break;
                    case EnvironmentAnimMode.SpinY:
                        item.Target.localRotation = item.BaseRotation *
                            Quaternion.Euler(0f, t * 36f * item.Amplitude, 0f);
                        break;
                    case EnvironmentAnimMode.PulseScale:
                        float s = 1f + Mathf.Sin(t * 2.3f) * 0.10f * item.Amplitude;
                        item.Target.localScale = item.BaseScale * s;
                        break;
                    case EnvironmentAnimMode.WaveArm:
                        item.Target.localRotation = item.BaseRotation *
                            Quaternion.Euler(0f, 0f, Mathf.Sin(t * 3.4f) * 26f * item.Amplitude);
                        break;
                    case EnvironmentAnimMode.ClockMinute:
                        // Un tour en 60 s de jeu : lisible, vivant, pas frénétique.
                        item.Target.localRotation = item.BaseRotation *
                            Quaternion.Euler(0f, 0f, -time * 6f * item.Speed);
                        break;
                    case EnvironmentAnimMode.ClockHour:
                        item.Target.localRotation = item.BaseRotation *
                            Quaternion.Euler(0f, 0f, -time * 0.5f * item.Speed - 115f);
                        break;
                    case EnvironmentAnimMode.TrainBob:
                        item.Target.localPosition = item.BasePosition +
                            new Vector3(0f, Mathf.Abs(Mathf.Sin(t * 5.2f)) * 0.022f * item.Amplitude, 0f);
                        item.Target.localRotation = item.BaseRotation *
                            Quaternion.Euler(0f, 0f, Mathf.Sin(t * 5.2f) * 0.55f * item.Amplitude);
                        break;
                    case EnvironmentAnimMode.DeerHead:
                        item.Target.localRotation = item.BaseRotation *
                            Quaternion.Euler(Mathf.Sin(t * 0.85f) * 7f * item.Amplitude,
                                Mathf.Sin(t * 0.53f) * 16f * item.Amplitude, 0f);
                        break;
                }
            }
        }
    }
}
