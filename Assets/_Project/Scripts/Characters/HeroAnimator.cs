using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    public enum HeroAnimState { Idle, Run, Jump, Slide, Stumble, Crash, Celebrate }

    /// <summary>
    /// Animation 100 % procédurale sur la hiérarchie nommée de HeroFactory.
    /// Aucun Animator Controller, aucune allocation par frame.
    /// Convention : héros face +Z ; rotation X négative = membre vers l'avant,
    /// rotation X positive des hanches = buste penché en avant.
    ///
    /// Niveau cartoon premium :
    ///  - anticipation (accroupissement avant les sauts de célébration,
    ///    bras qui se préparent, réception amortie Jump -> Run/Idle) ;
    ///  - squash &amp; stretch élastique (torse + tête, ressort sous-amorti
    ///    qui dépasse puis se stabilise) ;
    ///  - follow-through par ressorts indépendants : écharpe/accessoire,
    ///    barbe, bonnet, pompon (position), hotte — chacun avec sa raideur,
    ///    donc chacun accuse un retard différent, comme en dessin animé ;
    ///  - course dynamique (rebond double, torsion du buste, pompage des
    ///    bras, tête en contre-rotation), clignement des yeux en idle.
    /// Les nœuds optionnels (Beard/Hat/Pompon/Hotte) sont ignorés s'ils
    /// n'existent pas chez le héros courant (Zia/Kai/Amira).
    /// </summary>
    public class HeroAnimator : MonoBehaviour
    {
        public HeroAnimState State { get; private set; }
        public float SpeedFactor { get; private set; }

        private Transform _hips, _torso, _head, _armL, _armR, _forearmL, _forearmR;
        private Transform _legL, _legR, _shinL, _shinR, _accessory;
        private Transform _beard, _hat, _pompon, _hotte;
        private Transform _stars;
        private Vector3 _hipsBasePos;
        private Vector3 _torsoBaseScale = Vector3.one;
        private Vector3 _headBaseScale = Vector3.one;
        private Vector3 _pomponBasePos;
        private Vector3 _hotteBasePos;
        private Quaternion _accessoryBaseRot = Quaternion.identity;
        private Quaternion _beardBaseRot = Quaternion.identity;
        private Quaternion _hatBaseRot = Quaternion.identity;
        private Quaternion _hotteBaseRot = Quaternion.identity;
        private bool _refsReady;

        // Yeux collectés pour le clignement (échelles de base mémorisées).
        private readonly List<Transform> _eyes = new List<Transform>();
        private readonly List<Vector3> _eyeBaseScales = new List<Vector3>();
        private float _blinkTimer = 2.2f;
        private float _blinkPhase = -1f; // < 0 : pas de clignement en cours

        private HeroAnimState _returnState = HeroAnimState.Idle;
        private float _stateTime;
        private float _runPhase;
        private float _globalTime;
        private float _landSquash; // impulsion de réception (1 -> 0)

        // Ressorts de follow-through (angle Euler + vitesse angulaire).
        private struct Spring
        {
            public Vector3 Angle;
            public Vector3 Velocity;
        }

        private Spring _scarfSpring, _beardSpring, _hatSpring, _hotteSpring;
        private Vector3 _pomponOffset, _pomponVelocity;
        private float _squash = 1f, _squashVelocity;

        private struct Pose
        {
            public float HipsY;
            public float Squash; // 1 neutre, < 1 écrasé, > 1 étiré
            public Vector3 Hips, Head, ArmL, ArmR, ForearmL, ForearmR, LegL, LegR, ShinL, ShinR;
            public Vector3 Accessory, Beard, Hat, Hotte;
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
            // Réception : l'atterrissage écrase le corps un instant (anticipation
            // inverse) avant de repartir — le ressort de squash fait le reste.
            if (State == HeroAnimState.Jump && (state == HeroAnimState.Run || state == HeroAnimState.Idle))
                _landSquash = 1f;
            else if (State == HeroAnimState.Slide && state == HeroAnimState.Run)
                _landSquash = 0.55f;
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
            float springDt = Mathf.Min(dt, 1f / 30f); // stabilité des ressorts
            _stateTime += dt;
            _globalTime += dt;
            _landSquash = Mathf.Max(0f, _landSquash - dt * 4.5f);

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

            // Follow-through : chaque accessoire poursuit sa cible avec son
            // propre retard (écharpe souple, barbe lourde, bonnet vif, hotte massive).
            ApplySpring(_accessory, _accessoryBaseRot, ref _scarfSpring, pose.Accessory, 55f, 7.5f, springDt);
            ApplySpring(_beard, _beardBaseRot, ref _beardSpring, pose.Beard, 70f, 8.5f, springDt);
            ApplySpring(_hat, _hatBaseRot, ref _hatSpring, pose.Hat, 95f, 9f, springDt);
            ApplySpring(_hotte, _hotteBaseRot, ref _hotteSpring, pose.Hotte, 42f, 7f, springDt);
            if (_pompon != null)
            {
                // Le pompon est au bout du bonnet : il traîne en position.
                Vector3 target = new Vector3(
                    -_hatSpring.Angle.z * 0.0016f,
                    -Mathf.Abs(_hatSpring.Angle.x) * 0.0012f,
                    -_hatSpring.Angle.x * 0.0022f);
                Vector3 accel = (target - _pomponOffset) * 120f - _pomponVelocity * 9f;
                _pomponVelocity += accel * springDt;
                _pomponOffset += _pomponVelocity * springDt;
                _pompon.localPosition = _pomponBasePos + _pomponOffset;
            }
            if (_hotte != null)
            {
                // Rebond vertical de la hotte, déphasé par rapport aux hanches.
                float bob = State == HeroAnimState.Run
                    ? Mathf.Sin(_runPhase * 2f - 0.9f) * 0.018f * SpeedFactor : 0f;
                Vector3 hp = _hotteBasePos;
                hp.y += bob;
                _hotte.localPosition = Vector3.Lerp(_hotte.localPosition, hp, k);
            }

            // Squash & stretch élastique : ressort sous-amorti vers la cible,
            // volume conservé (XZ compense Y), tête en version atténuée.
            float squashTarget = pose.Squash - _landSquash * 0.16f;
            float squashAccel = (squashTarget - _squash) * 150f - _squashVelocity * 11f;
            _squashVelocity += squashAccel * springDt;
            _squash = Mathf.Clamp(_squash + _squashVelocity * springDt, 0.72f, 1.30f);
            float widen = 1f / Mathf.Sqrt(_squash);
            if (_torso != null)
            {
                float breathe = (State == HeroAnimState.Idle || State == HeroAnimState.Celebrate)
                    ? 1f + Mathf.Sin(_globalTime * 2.4f) * 0.025f : 1f;
                _torso.localScale = new Vector3(
                    _torsoBaseScale.x * widen * breathe,
                    _torsoBaseScale.y * _squash,
                    _torsoBaseScale.z * widen * breathe);
            }
            if (_head != null)
            {
                float headSquash = 1f + (_squash - 1f) * 0.55f;
                float headWiden = 1f / Mathf.Sqrt(headSquash);
                _head.localScale = new Vector3(
                    _headBaseScale.x * headWiden,
                    _headBaseScale.y * headSquash,
                    _headBaseScale.z * headWiden);
            }

            UpdateBlink(dt);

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

        /// <summary>Ressort angulaire semi-implicite : retard + dépassement cartoon.</summary>
        private static void ApplySpring(Transform joint, Quaternion baseRot, ref Spring spring,
            Vector3 targetEuler, float stiffness, float damping, float dt)
        {
            if (joint == null) return;
            Vector3 accel = (targetEuler - spring.Angle) * stiffness - spring.Velocity * damping;
            spring.Velocity += accel * dt;
            spring.Angle += spring.Velocity * dt;
            joint.localRotation = baseRot * Quaternion.Euler(spring.Angle);
        }

        private void UpdateBlink(float dt)
        {
            if (_eyes.Count == 0) return;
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
            else if (State != HeroAnimState.Crash)
            {
                _blinkTimer -= dt;
                if (_blinkTimer <= 0f) _blinkPhase = 0f;
            }
            for (int i = 0; i < _eyes.Count; i++)
            {
                if (_eyes[i] == null) continue;
                Vector3 s = _eyeBaseScales[i];
                s.y *= scaleY;
                _eyes[i].localScale = s;
            }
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
                {
                    float swing = Mathf.Sin(_runPhase);
                    float swingOpp = Mathf.Sin(_runPhase + Mathf.PI);
                    float amp = 42f * (0.85f + 0.15f * SpeedFactor);
                    // Rebond double : un appui par pas, corps qui s'écrase à l'appui.
                    float bounce = Mathf.Abs(Mathf.Cos(_runPhase));
                    p.HipsY += bounce * 0.075f - 0.025f;
                    p.Squash = 1f + (bounce - 0.55f) * 0.09f;
                    // Torsion buste/bassin + inclinaison avant selon la vitesse.
                    p.Hips = new Vector3(11f + 5f * SpeedFactor, swing * 9f, swing * 3.5f);
                    p.Head = new Vector3(-7f - bounce * 3f, swingOpp * 6f, swingOpp * 2f);
                    // Pompage des bras, avant-bras qui se replient en remontant.
                    p.ArmL = new Vector3(swingOpp * amp, 0f, -11f - Mathf.Max(0f, swingOpp) * 6f);
                    p.ArmR = new Vector3(swing * amp, 0f, 11f + Mathf.Max(0f, swing) * 6f);
                    p.ForearmL = new Vector3(-52f - Mathf.Max(0f, swingOpp) * 34f, 0f, 0f);
                    p.ForearmR = new Vector3(-52f - Mathf.Max(0f, swing) * 34f, 0f, 0f);
                    p.LegL = new Vector3(swing * amp * 1.18f, 0f, -3f);
                    p.LegR = new Vector3(swingOpp * amp * 1.18f, 0f, 3f);
                    // Talon qui remonte derrière quand la jambe recule.
                    p.ShinL = new Vector3(Mathf.Max(0f, swing) * 82f + 9f, 0f, 0f);
                    p.ShinR = new Vector3(Mathf.Max(0f, swingOpp) * 82f + 9f, 0f, 0f);
                    // Écharpe qui flotte au vent, barbe qui traîne, bonnet qui danse,
                    // hotte qui balance en retard : les ressorts font le reste.
                    p.Accessory = new Vector3(20f + Mathf.Sin(_runPhase * 2f) * 11f, swing * 6f, swing * 9f);
                    p.Beard = new Vector3(13f + Mathf.Sin(_runPhase * 2f - 0.6f) * 6f, 0f, swing * 4f);
                    p.Hat = new Vector3(-7f + Mathf.Sin(_runPhase * 2f - 0.4f) * 5f, 0f, swing * 6f);
                    p.Hotte = new Vector3(-4f + Mathf.Sin(_runPhase * 2f - 0.9f) * 4f, swingOpp * 4f, swingOpp * 5f);
                    break;
                }
                case HeroAnimState.Jump:
                {
                    // Décollage étiré, sommet regroupé, préparation de réception.
                    float air = Mathf.Sin(Mathf.Min(t * 3.2f, Mathf.PI));
                    float takeoff = Mathf.Clamp01(1f - t / 0.16f);
                    float landingPrep = Mathf.Clamp01((t - 0.52f) / 0.25f);
                    p.HipsY += 0.04f;
                    p.Squash = 1f + takeoff * 0.13f - air * 0.03f - landingPrep * 0.05f;
                    p.Hips = new Vector3(15f - air * 9f + landingPrep * 6f, 0f, 0f);
                    p.Head = new Vector3(-11f + landingPrep * 7f, 0f, 0f);
                    // Bras : balancier bas (anticipation) -> levés -> écartés réception.
                    p.ArmL = new Vector3(-35f + takeoff * 45f, 0f, -125f + landingPrep * 45f);
                    p.ArmR = new Vector3(25f + takeoff * 35f, 0f, 125f - landingPrep * 45f);
                    p.ForearmL = new Vector3(-20f - air * 18f, 0f, 0f);
                    p.ForearmR = new Vector3(-20f - air * 18f, 0f, 0f);
                    p.LegL = new Vector3(-58f + landingPrep * 34f, 0f, -6f); // genou avant levé
                    p.ShinL = new Vector3(62f - landingPrep * 40f, 0f, 0f);
                    p.LegR = new Vector3(34f - landingPrep * 22f, 0f, 6f);   // jambe arrière tendue
                    p.ShinR = new Vector3(18f + landingPrep * 14f, 0f, 0f);
                    p.Accessory = new Vector3(34f, 0f, 0f);
                    p.Beard = new Vector3(22f, 0f, 0f);   // barbe plaquée en arrière
                    p.Hat = new Vector3(-16f, 0f, 4f);    // bonnet qui menace de s'envoler
                    p.Hotte = new Vector3(-10f, 0f, 0f);
                    break;
                }
                case HeroAnimState.Slide:
                {
                    // Entrée étirée puis écrasée, hanches basses, buste en arrière.
                    float entry = Mathf.Clamp01(t / 0.18f);
                    p.HipsY = Mathf.Lerp(_hipsBasePos.y, 0.40f, entry);
                    p.Squash = 1f + (1f - entry) * 0.08f - entry * 0.07f;
                    p.Hips = new Vector3(-52f * entry, 0f, 0f);
                    p.Head = new Vector3(38f * entry, Mathf.Sin(_globalTime * 7f) * 3f, 0f);
                    p.ArmL = new Vector3(38f, 0f, -40f);
                    p.ArmR = new Vector3(38f, 0f, 40f);
                    p.ForearmL = new Vector3(-15f, 0f, 0f);
                    p.ForearmR = new Vector3(-15f, 0f, 0f);
                    p.LegL = new Vector3(-34f, 0f, -5f); // -34 local -52 hanches = -86 monde
                    p.LegR = new Vector3(-30f, 0f, 5f);
                    p.ShinL = new Vector3(4f, 0f, 0f);
                    p.ShinR = new Vector3(10f, 0f, 0f);
                    p.Accessory = new Vector3(-28f, 0f, 6f); // écharpe qui traîne au sol
                    p.Beard = new Vector3(-12f, 0f, 0f);     // barbe projetée en avant
                    p.Hat = new Vector3(10f, 0f, -5f);
                    p.Hotte = new Vector3(14f, 0f, 0f);
                    break;
                }
                case HeroAnimState.Stumble:
                {
                    // Moulinet de bras désespéré, buste qui tangue, pas chassés.
                    float decay = 1f - Mathf.Clamp01(t / 0.65f);
                    float wobble = Mathf.Sin(t * 26f) * decay;
                    float windmill = Mathf.Sin(t * 19f) * decay;
                    p.HipsY += Mathf.Abs(Mathf.Sin(t * 13f)) * 0.055f * decay;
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
                    // Chute en avant, impact écrasé, sonné, accessoires qui retombent.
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
                {
                    // Anticipation accroupie -> saut étiré -> réception écrasée, en boucle.
                    float cycle = t * 6.5f;
                    float hop = Mathf.Abs(Mathf.Sin(cycle));
                    float crouch = Mathf.Pow(Mathf.Max(0f, -Mathf.Cos(cycle)), 2f);
                    float wave = Mathf.Sin(t * 13f);
                    p.HipsY += hop * 0.21f - crouch * 0.05f;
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
                    break;
                }
                default: // Idle : respiration, transfert de poids, petit salut périodique
                {
                    float breathe = Mathf.Sin(_globalTime * 2.4f);
                    float sway = Mathf.Sin(_globalTime * 1.3f);
                    // Salut : 1,6 s toutes les 4,5 s, avec petite anticipation.
                    float cycle = _globalTime % 4.5f;
                    float waveAmount = cycle < 1.6f ? Mathf.Sin(cycle / 1.6f * Mathf.PI) : 0f;
                    float waveSwing = Mathf.Sin(_globalTime * 11f) * 22f * waveAmount;
                    p.HipsY += breathe * 0.012f - waveAmount * 0.01f;
                    p.Squash = 1f + breathe * 0.018f + waveAmount * 0.03f;
                    p.Hips = new Vector3(2f, sway * 4f, sway * 2.5f);
                    p.Head = new Vector3(-3f + breathe * 2f, sway * 9f + waveAmount * 6f, sway * 3f);
                    p.ArmL = new Vector3(sway * 5f, 0f, -10f - breathe * 2f);
                    p.ArmR = new Vector3(sway * -5f, 0f, Mathf.Lerp(10f + breathe * 2f, 152f, waveAmount));
                    p.ForearmL = new Vector3(-15f, 0f, 0f);
                    p.ForearmR = new Vector3(-15f, 0f, waveSwing);
                    p.LegL = new Vector3(0f, 0f, -4f);
                    p.LegR = new Vector3(0f, 0f, 4f);
                    p.ShinL = new Vector3(3f, 0f, 0f);
                    p.ShinR = new Vector3(3f, 0f, 0f);
                    p.Accessory = new Vector3(sway * 6f, 0f, sway * 5f);
                    p.Beard = new Vector3(breathe * 2.5f, 0f, sway * 2f);
                    p.Hat = new Vector3(breathe * 1.5f, 0f, sway * 2f);
                    p.Hotte = new Vector3(breathe * 1.5f, 0f, sway * 1.5f);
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
            _beard = FindDeep(transform, "Beard");
            _hat = FindDeep(transform, "Hat");
            _pompon = FindDeep(transform, "Pompon");
            _hotte = FindDeep(transform, "Hotte");
            _hipsBasePos = _hips.localPosition;
            if (_torso != null) _torsoBaseScale = _torso.localScale;
            if (_head != null) _headBaseScale = _head.localScale;
            if (_accessory != null) _accessoryBaseRot = _accessory.localRotation;
            if (_beard != null) _beardBaseRot = _beard.localRotation;
            if (_hat != null) _hatBaseRot = _hat.localRotation;
            if (_hotte != null)
            {
                _hotteBaseRot = _hotte.localRotation;
                _hotteBasePos = _hotte.localPosition;
            }
            if (_pompon != null) _pomponBasePos = _pompon.localPosition;
            CollectEyes(transform);
            BuildStars();
            _refsReady = true;
        }

        private void CollectEyes(Transform root)
        {
            if (root.name == "EyeWhite" || root.name == "Pupil" || root.name == "Glint")
            {
                _eyes.Add(root);
                _eyeBaseScales.Add(root.localScale);
            }
            for (int i = 0; i < root.childCount; i++)
                CollectEyes(root.GetChild(i));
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
