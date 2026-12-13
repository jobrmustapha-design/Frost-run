using UnityEngine;

namespace PereNoelDash
{
    public enum HeroAnimState { Idle, Run, Jump, Slide, Stumble, Crash, Celebrate }

    /// <summary>
    /// Animation 100 % procédurale sur la hiérarchie nommée de HeroFactory.
    /// Aucun Animator Controller, aucune allocation par frame.
    /// Convention : héros face +Z ; rotation X négative = membre vers l'avant,
    /// rotation X positive des hanches = buste penché en avant.
    /// </summary>
    public class HeroAnimator : MonoBehaviour
    {
        public HeroAnimState State { get; private set; }
        public float SpeedFactor { get; private set; }

        private Transform _hips, _torso, _head, _armL, _armR, _forearmL, _forearmR;
        private Transform _legL, _legR, _shinL, _shinR, _accessory;
        private Transform _stars;
        private Vector3 _hipsBasePos;
        private Vector3 _torsoBaseScale = Vector3.one;
        private Quaternion _accessoryBaseRot = Quaternion.identity;
        private bool _refsReady;

        private HeroAnimState _returnState = HeroAnimState.Idle;
        private float _stateTime;
        private float _runPhase;
        private float _globalTime;

        private struct Pose
        {
            public float HipsY;
            public Vector3 Hips, Head, ArmL, ArmR, ForearmL, ForearmR, LegL, LegR, ShinL, ShinR, Accessory;
        }

        private void Awake()
        {
            SpeedFactor = 1f;
            State = HeroAnimState.Idle;
            EnsureRefs();
        }

        // ---------- API publique ----------
        public void PlayIdle() { SetState(HeroAnimState.Idle); }
        public void PlayRun() { SetState(HeroAnimState.Run); }
        public void PlayJump() { SetState(HeroAnimState.Jump); }
        public void PlaySlide() { SetState(HeroAnimState.Slide); }
        public void PlayCrash() { SetState(HeroAnimState.Crash); }
        public void PlayCelebrate() { SetState(HeroAnimState.Celebrate); }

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

        private void SetState(HeroAnimState state)
        {
            EnsureRefs();
            // Appels répétés du même état continu : ne pas relancer le cycle.
            if (state == State && (state == HeroAnimState.Run || state == HeroAnimState.Idle
                || state == HeroAnimState.Celebrate || state == HeroAnimState.Crash))
                return;
            State = state;
            _stateTime = 0f;
            if (_stars != null) _stars.gameObject.SetActive(state == HeroAnimState.Crash);
        }

        // ---------- boucle ----------
        private void Update()
        {
            if (!_refsReady) { EnsureRefs(); if (!_refsReady) return; }
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _stateTime += dt;
            _globalTime += dt;

            if (State == HeroAnimState.Stumble && _stateTime > 0.65f)
                SetState(_returnState);
            if (State == HeroAnimState.Run)
                _runPhase += dt * 9.2f * SpeedFactor;

            Pose pose = ComputePose();
            float blendSpeed = State == HeroAnimState.Run ? 20f : 11f;
            float k = 1f - Mathf.Exp(-dt * blendSpeed);

            Vector3 hipsPos = _hipsBasePos;
            hipsPos.y = pose.HipsY;
            _hips.localPosition = Vector3.Lerp(_hips.localPosition, hipsPos, k);
            Apply(_hips, pose.Hips, k);
            Apply(_head, pose.Head, k);
            Apply(_armL, pose.ArmL, k);
            Apply(_armR, pose.ArmR, k);
            Apply(_forearmL, pose.ForearmL, k);
            Apply(_forearmR, pose.ForearmR, k);
            Apply(_legL, pose.LegL, k);
            Apply(_legR, pose.LegR, k);
            Apply(_shinL, pose.ShinL, k);
            Apply(_shinR, pose.ShinR, k);
            if (_accessory != null)
            {
                Quaternion target = _accessoryBaseRot * Quaternion.Euler(pose.Accessory);
                _accessory.localRotation = Quaternion.Slerp(_accessory.localRotation, target, k);
            }

            // Respiration du torse en idle / célébration.
            if (_torso != null)
            {
                float breathe = (State == HeroAnimState.Idle || State == HeroAnimState.Celebrate)
                    ? 1f + Mathf.Sin(_globalTime * 2.4f) * 0.025f : 1f;
                Vector3 targetScale = _torsoBaseScale;
                targetScale.x *= breathe;
                targetScale.z *= breathe;
                _torso.localScale = Vector3.Lerp(_torso.localScale, targetScale, k);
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

        private static void Apply(Transform joint, Vector3 euler, float k)
        {
            if (joint == null) return;
            joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Euler(euler), k);
        }

        // ---------- poses ----------
        private Pose ComputePose()
        {
            Pose p = new Pose();
            p.HipsY = _hipsBasePos.y;
            float t = _stateTime;

            switch (State)
            {
                case HeroAnimState.Run:
                {
                    float swing = Mathf.Sin(_runPhase);
                    float swingOpp = Mathf.Sin(_runPhase + Mathf.PI);
                    float amp = 40f * (0.85f + 0.15f * SpeedFactor);
                    p.HipsY += Mathf.Abs(Mathf.Cos(_runPhase)) * 0.07f - 0.02f;
                    p.Hips = new Vector3(10f + 4f * SpeedFactor, swing * 7f, swing * 3f);
                    p.Head = new Vector3(-6f, swingOpp * 5f, 0f);
                    p.ArmL = new Vector3(swingOpp * amp, 0f, -10f);
                    p.ArmR = new Vector3(swing * amp, 0f, 10f);
                    p.ForearmL = new Vector3(-55f - Mathf.Max(0f, swingOpp) * 25f, 0f, 0f);
                    p.ForearmR = new Vector3(-55f - Mathf.Max(0f, swing) * 25f, 0f, 0f);
                    p.LegL = new Vector3(swing * amp * 1.15f, 0f, -3f);
                    p.LegR = new Vector3(swingOpp * amp * 1.15f, 0f, 3f);
                    // Talon qui remonte derrière quand la jambe recule.
                    p.ShinL = new Vector3(Mathf.Max(0f, swing) * 75f + 8f, 0f, 0f);
                    p.ShinR = new Vector3(Mathf.Max(0f, swingOpp) * 75f + 8f, 0f, 0f);
                    p.Accessory = new Vector3(18f + Mathf.Sin(_runPhase * 2f) * 10f, 0f, swing * 8f);
                    break;
                }
                case HeroAnimState.Jump:
                {
                    float air = Mathf.Sin(Mathf.Min(t * 3.2f, Mathf.PI)); // montée puis descente
                    p.HipsY += 0.04f;
                    p.Hips = new Vector3(14f - air * 8f, 0f, 0f);
                    p.Head = new Vector3(-10f, 0f, 0f);
                    p.ArmL = new Vector3(-35f, 0f, -125f);
                    p.ArmR = new Vector3(25f, 0f, 125f);
                    p.ForearmL = new Vector3(-20f, 0f, 0f);
                    p.ForearmR = new Vector3(-20f, 0f, 0f);
                    p.LegL = new Vector3(-58f, 0f, -6f);  // genou avant levé
                    p.ShinL = new Vector3(62f, 0f, 0f);
                    p.LegR = new Vector3(34f, 0f, 6f);    // jambe arrière tendue
                    p.ShinR = new Vector3(18f, 0f, 0f);
                    p.Accessory = new Vector3(30f, 0f, 0f);
                    break;
                }
                case HeroAnimState.Slide:
                {
                    // Hanches basses, buste en arrière, jambes tendues devant.
                    p.HipsY = 0.40f;
                    p.Hips = new Vector3(-52f, 0f, 0f);
                    p.Head = new Vector3(38f, 0f, 0f);
                    p.ArmL = new Vector3(38f, 0f, -38f);
                    p.ArmR = new Vector3(38f, 0f, 38f);
                    p.ForearmL = new Vector3(-15f, 0f, 0f);
                    p.ForearmR = new Vector3(-15f, 0f, 0f);
                    p.LegL = new Vector3(-34f, 0f, -5f); // -34 local -52 hanches = -86 monde
                    p.LegR = new Vector3(-30f, 0f, 5f);
                    p.ShinL = new Vector3(4f, 0f, 0f);
                    p.ShinR = new Vector3(10f, 0f, 0f);
                    p.Accessory = new Vector3(-25f, 0f, 0f);
                    break;
                }
                case HeroAnimState.Stumble:
                {
                    float decay = 1f - Mathf.Clamp01(t / 0.65f);
                    float wobble = Mathf.Sin(t * 26f) * decay;
                    p.HipsY += Mathf.Abs(Mathf.Sin(t * 13f)) * 0.05f * decay;
                    p.Hips = new Vector3(16f + wobble * 14f, wobble * 10f, wobble * 8f);
                    p.Head = new Vector3(-8f, -wobble * 12f, wobble * 10f);
                    p.ArmL = new Vector3(wobble * 70f, 0f, -70f);
                    p.ArmR = new Vector3(-wobble * 70f, 0f, 70f);
                    p.ForearmL = new Vector3(-30f, 0f, 0f);
                    p.ForearmR = new Vector3(-30f, 0f, 0f);
                    p.LegL = new Vector3(-28f, 0f, -8f);
                    p.LegR = new Vector3(20f, 0f, 8f);
                    p.ShinL = new Vector3(30f, 0f, 0f);
                    p.ShinR = new Vector3(12f, 0f, 0f);
                    p.Accessory = new Vector3(wobble * 25f, 0f, wobble * 15f);
                    break;
                }
                case HeroAnimState.Crash:
                {
                    // Chute en avant, sonné, petits sursauts de tête.
                    float settle = Mathf.Clamp01(t * 3.5f);
                    p.HipsY = Mathf.Lerp(_hipsBasePos.y, 0.36f, settle);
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
                    p.Accessory = new Vector3(20f, 0f, 12f);
                    break;
                }
                case HeroAnimState.Celebrate:
                {
                    float hop = Mathf.Abs(Mathf.Sin(t * 6.5f));
                    float wave = Mathf.Sin(t * 13f);
                    p.HipsY += hop * 0.20f;
                    p.Hips = new Vector3(-4f, wave * 6f, wave * 4f);
                    p.Head = new Vector3(-12f, 0f, wave * 6f);
                    p.ArmL = new Vector3(0f, 0f, -158f + wave * 16f);
                    p.ArmR = new Vector3(0f, 0f, 158f - wave * 16f);
                    p.ForearmL = new Vector3(-12f, 0f, wave * 14f);
                    p.ForearmR = new Vector3(-12f, 0f, -wave * 14f);
                    p.LegL = new Vector3(-16f * hop, 0f, -7f);
                    p.LegR = new Vector3(12f * hop, 0f, 7f);
                    p.ShinL = new Vector3(24f * hop, 0f, 0f);
                    p.ShinR = new Vector3(16f * hop, 0f, 0f);
                    p.Accessory = new Vector3(-14f + wave * 10f, 0f, wave * 10f);
                    break;
                }
                default: // Idle : respiration + petit salut périodique
                {
                    float breathe = Mathf.Sin(_globalTime * 2.4f);
                    float sway = Mathf.Sin(_globalTime * 1.3f);
                    // Salut : 1,6 s toutes les 4,5 s.
                    float cycle = _globalTime % 4.5f;
                    float waveAmount = cycle < 1.6f ? Mathf.Sin(cycle / 1.6f * Mathf.PI) : 0f;
                    float waveSwing = Mathf.Sin(_globalTime * 11f) * 22f * waveAmount;
                    p.HipsY += breathe * 0.012f;
                    p.Hips = new Vector3(2f, sway * 4f, sway * 2f);
                    p.Head = new Vector3(-3f + breathe * 2f, sway * 9f, sway * 3f);
                    p.ArmL = new Vector3(sway * 5f, 0f, -9f - breathe * 2f);
                    p.ArmR = new Vector3(sway * -5f, 0f, Mathf.Lerp(9f + breathe * 2f, 152f, waveAmount));
                    p.ForearmL = new Vector3(-14f, 0f, 0f);
                    p.ForearmR = new Vector3(-14f, 0f, waveSwing);
                    p.LegL = new Vector3(0f, 0f, -4f);
                    p.LegR = new Vector3(0f, 0f, 4f);
                    p.ShinL = new Vector3(3f, 0f, 0f);
                    p.ShinR = new Vector3(3f, 0f, 0f);
                    p.Accessory = new Vector3(sway * 5f, 0f, sway * 4f);
                    break;
                }
            }
            return p;
        }

        // ---------- références hiérarchie ----------
        private void EnsureRefs()
        {
            if (_refsReady) return;
            _hips = FindDeep(transform, "Hips");
            if (_hips == null) return;
            _torso = FindDeep(transform, "Torso");
            _head = FindDeep(transform, "Head");
            _armL = FindDeep(transform, "ArmL");
            _armR = FindDeep(transform, "ArmR");
            _forearmL = FindDeep(transform, "ForearmL");
            _forearmR = FindDeep(transform, "ForearmR");
            _legL = FindDeep(transform, "LegL");
            _legR = FindDeep(transform, "LegR");
            _shinL = FindDeep(transform, "ShinL");
            _shinR = FindDeep(transform, "ShinR");
            _accessory = FindDeep(transform, "Scarf");
            if (_accessory == null) _accessory = FindDeep(transform, "Accessory");
            _hipsBasePos = _hips.localPosition;
            if (_torso != null) _torsoBaseScale = _torso.localScale;
            if (_accessory != null) _accessoryBaseRot = _accessory.localRotation;
            BuildStars();
            _refsReady = true;
        }

        private void BuildStars()
        {
            if (_stars != null) return;
            _stars = PrimitiveBuilder.Group(transform, "CrashStars", new Vector3(0f, 1.92f, 0f));
            Material gold = MaterialLibrary.GetMetallic(DesignSystem.PremiumGold, 0.9f);
            for (int i = 0; i < 3; i++)
            {
                float angle = i / 3f * Mathf.PI * 2f;
                PrimitiveBuilder.Star(_stars, "Star" + i,
                    new Vector3(Mathf.Cos(angle) * 0.34f, 0f, Mathf.Sin(angle) * 0.34f),
                    0.20f, gold, new Vector3(0f, -angle * Mathf.Rad2Deg, 0f));
            }
            _stars.gameObject.SetActive(false);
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
    }
}
