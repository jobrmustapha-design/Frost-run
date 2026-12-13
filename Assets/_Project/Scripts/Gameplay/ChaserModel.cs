using UnityEngine;

namespace PereNoelDash
{
    /// <summary>Paramètres d'animation procédurale du poursuivant (0..1 sauf Running).</summary>
    public struct ChaserAnimParams
    {
        public bool Running;        // course lourde active
        public float Speed01;       // vitesse de course normalisée
        public float Threat01;      // proximité du joueur (bras qui attrapent, sourcils)
        public float Air01;         // en l'air (saut mimé)
        public float Slide01;       // glissade mimée
        public float Capture01;     // capture en cours (bras qui se referment)
        public float Celebrate01;   // victoire du poursuivant (sauts, bras levés)
        public float Roar01;        // rugissement (tête en arrière, mâchoire ouverte)
        public float LeanX;         // inclinaison latérale (changement de voie), degrés
    }

    /// <summary>
    /// « Givre », le yéti-gobelin voleur de cadeaux : modèle 100 % procédural
    /// (PrimitiveBuilder / MaterialLibrary, aucun asset externe), ~2,45 m,
    /// cornes de glace, crinière givrée, gros sac de cadeaux volés dans le dos
    /// (c'est le dos que la caméra voit : sac, écharpe, piques de glace et
    /// queue sont soignés), yeux expressifs, dents rigolotes — impressionnant
    /// mais jamais horrifique.
    ///
    /// Animation 100 % procédurale par pivots : course lourde (hanches qui
    /// roulent, bras qui balancent puis tentent d'attraper quand Threat01
    /// monte), saut/glissade mimés, capture (bras qui se referment), rugis-
    /// sement, célébration, clignement, oreilles/queue/sac en retard élastique.
    /// Tick() retourne -1, ou 0/1 quand un pied touche le sol (pas lourds +
    /// neige, synchronisés par ChaserController).
    /// Convention : origine au sol, face vers +Z (comme les héros).
    /// </summary>
    public class ChaserModel
    {
        public Transform Root { get; private set; }
        public float RunPhase { get; private set; }

        private Transform _hips, _torso, _head, _jaw, _sack, _tail, _scarfTail;
        private Transform _armL, _armR, _foreL, _foreR, _handL, _handR;
        private Transform _legL, _legR, _shinL, _shinR;
        private Transform _earL, _earR, _browL, _browR, _eyeL, _eyeR;
        private Vector3 _hipsBase, _sackBase, _eyeScaleL, _eyeScaleR;
        private float _time, _blinkTimer = 2.4f, _blink01;
        private int _lastStepSide = -1;

        private static Color Hex(int rgb) { return DesignSystem.Hex(rgb); }

        public static ChaserModel Build(Transform parent)
        {
            ChaserModel m = new ChaserModel();
            m.BuildInternal(parent);
            return m;
        }

        private void BuildInternal(Transform parent)
        {
            Material fur      = MaterialLibrary.GetFur(Hex(0x2E6FA8));       // bleu glacé
            Material furDark  = MaterialLibrary.GetFur(Hex(0x1F4E7A));
            Material furPale  = MaterialLibrary.GetFur(Hex(0xD9F2FF));       // crinière / ventre
            Material muzzle   = MaterialLibrary.GetSkin(Hex(0xBFE3F5));
            Material ice      = MaterialLibrary.GetIce(Hex(0x9FE8FF), 0.35f);
            Material iceDeep  = MaterialLibrary.GetIce(Hex(0x4FB6E8), 0.20f);
            Material white    = MaterialLibrary.GetGlossy(Hex(0xFFFFFF));
            Material pupilMat = MaterialLibrary.GetGlossy(Hex(0x14213D));
            Material noseMat  = MaterialLibrary.GetGlossy(Hex(0x24365E));
            Material cheekMat = MaterialLibrary.Get(Hex(0xFF9DB0));
            Material sackMat  = MaterialLibrary.GetFabric(Hex(0xB03046));    // sac rouge volé
            Material sackDark = MaterialLibrary.GetFabric(Hex(0x7E1F33));
            Material patchMat = MaterialLibrary.GetFabric(Hex(0x2FA8A0));
            Material leather  = MaterialLibrary.GetLeather(Hex(0x6B4226));
            Material gold     = MaterialLibrary.GetGold(DesignSystem.PremiumGold, 0.25f);
            Material scarfMat = MaterialLibrary.GetFabric(DesignSystem.CoralRed);
            Material vestMat  = MaterialLibrary.GetFabric(Hex(0x175E63));
            Material giftRed  = MaterialLibrary.GetGlossy(Hex(0xE63946));
            Material giftGrn  = MaterialLibrary.GetGlossy(Hex(0x2FA84F));
            Material giftBlu  = MaterialLibrary.GetGlossy(Hex(0x3A86FF));

            Root = PrimitiveBuilder.Group(parent, "ChaserModel", Vector3.zero);
            _hips = PrimitiveBuilder.Group(Root, "Hips", new Vector3(0f, 1.04f, 0f));
            _hipsBase = _hips.localPosition;

            // ---------- Bassin / ventre ----------
            PrimitiveBuilder.Blob(_hips, "Pelvis", new Vector3(0f, 0.02f, -0.02f),
                new Vector3(0.92f, 0.72f, 0.78f), fur, Vector3.zero, 0.15f, -0.1f);
            PrimitiveBuilder.FluffyBall(_hips, "TailTuftBase", new Vector3(0f, 0.10f, -0.40f),
                0.42f, furPale, 7);
            _tail = PrimitiveBuilder.Group(_hips, "Tail", new Vector3(0f, 0.08f, -0.44f));
            PrimitiveBuilder.Tube(_tail, "TailTube", new[]
            {
                Vector3.zero, new Vector3(0.05f, -0.16f, -0.30f),
                new Vector3(0.16f, -0.34f, -0.52f), new Vector3(0.30f, -0.30f, -0.68f)
            }, 0.13f, 0.07f, fur, 8);
            PrimitiveBuilder.FluffyBall(_tail, "TailTip", new Vector3(0.32f, -0.28f, -0.70f),
                0.34f, furPale, 7);

            // ---------- Torse ----------
            _torso = PrimitiveBuilder.Group(_hips, "Torso", new Vector3(0f, 0.10f, 0f));
            PrimitiveBuilder.Blob(_torso, "Chest", new Vector3(0f, 0.42f, 0f),
                new Vector3(1.14f, 1.06f, 0.88f), fur, Vector3.zero, 0.28f, -0.22f);
            PrimitiveBuilder.Blob(_torso, "Belly", new Vector3(0f, 0.30f, 0.30f),
                new Vector3(0.78f, 0.86f, 0.52f), furPale, Vector3.zero, 0.2f, -0.15f);
            // Gilet ouvert (panneaux latéraux + dos), bretelles du sac.
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Blob(_torso, "VestSide", new Vector3(s * 0.50f, 0.42f, 0.10f),
                    new Vector3(0.34f, 0.92f, 0.72f), vestMat, new Vector3(0f, 0f, s * -7f), 0.25f, -0.1f);
                PrimitiveBuilder.Ribbon(_torso, "SackStrap", new[]
                {
                    new Vector3(s * 0.30f, 0.82f, 0.34f), new Vector3(s * 0.38f, 0.92f, -0.05f),
                    new Vector3(s * 0.30f, 0.66f, -0.44f)
                }, 0.15f, 0.035f, leather);
                PrimitiveBuilder.Sphere(_torso, "StrapStud", new Vector3(s * 0.31f, 0.80f, 0.40f), 0.09f, gold, false);
            }
            PrimitiveBuilder.Blob(_torso, "VestBack", new Vector3(0f, 0.46f, -0.40f),
                new Vector3(0.92f, 0.94f, 0.30f), vestMat, Vector3.zero, 0.3f, -0.1f);
            // Ceinture + boucle dorée (devant) + clochettes.
            PrimitiveBuilder.Torus(_torso, "Belt", new Vector3(0f, 0.02f, 0f), 0.50f, 0.075f,
                leather, new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.RoundedBox(_torso, "Buckle", new Vector3(0f, 0.02f, 0.52f),
                new Vector3(0.24f, 0.20f, 0.07f), 0.03f, gold);
            for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                float a = i * 0.42f;
                PrimitiveBuilder.Sphere(_torso, "BeltBell",
                    new Vector3(Mathf.Sin(a) * 0.52f, -0.06f, Mathf.Cos(a) * 0.52f), 0.10f, gold, false);
            }
            // Piques de glace le long du dos (silhouette lisible de dos).
            for (int i = 0; i < 4; i++)
            {
                float y = 0.86f - i * 0.24f;
                PrimitiveBuilder.Cone(_torso, "SpineSpike", new Vector3(0f, y, -0.52f),
                    0.11f - i * 0.012f, 0.42f - i * 0.05f, ice, new Vector3(-38f, 0f, 0f));
            }

            // ---------- Sac de cadeaux volés (la star, côté caméra) ----------
            _sack = PrimitiveBuilder.Group(_torso, "GiftSack", new Vector3(0f, 0.52f, -0.62f));
            _sackBase = _sack.localPosition;
            BuildSackBody(_sack, sackMat);
            PrimitiveBuilder.Torus(_sack, "SackRim", new Vector3(0f, 0.46f, 0f), 0.34f, 0.09f,
                sackDark, new Vector3(90f, 0f, 0f));
            PrimitiveBuilder.RoundedBox(_sack, "Patch", new Vector3(-0.30f, -0.12f, -0.42f),
                new Vector3(0.34f, 0.30f, 0.06f), 0.04f, patchMat, new Vector3(0f, 18f, -8f));
            PrimitiveBuilder.Star(_sack, "PatchStar", new Vector3(0.30f, 0.08f, -0.48f),
                0.30f, gold, new Vector3(0f, 180f, 12f));
            // Cadeaux qui dépassent du sac.
            BuildGift(_sack, new Vector3(-0.24f, 0.62f, -0.05f), 0.42f, giftRed, gold, new Vector3(-8f, 20f, -14f));
            BuildGift(_sack, new Vector3(0.26f, 0.66f, 0.06f), 0.36f, giftGrn, giftRed, new Vector3(10f, -24f, 16f));
            BuildGift(_sack, new Vector3(0.02f, 0.78f, -0.20f), 0.32f, giftBlu, white, new Vector3(4f, 40f, 6f));
            // Canne en sucre géante plantée dans le sac.
            PrimitiveBuilder.Tube(_sack, "CandyCane", new[]
            {
                new Vector3(0.42f, 0.30f, -0.18f), new Vector3(0.52f, 0.78f, -0.24f),
                new Vector3(0.50f, 1.08f, -0.24f), new Vector3(0.32f, 1.20f, -0.24f),
                new Vector3(0.18f, 1.08f, -0.24f)
            }, 0.055f, 0.055f, white, 8);
            for (int i = 0; i < 4; i++)
                PrimitiveBuilder.Torus(_sack, "CaneStripe",
                    new Vector3(0.455f + i * 0.02f, 0.52f + i * 0.16f, -0.21f - i * 0.01f),
                    0.058f, 0.022f, giftRed, new Vector3(90f, 0f, 18f), false);

            // ---------- Écharpe (flotte derrière, très visible) ----------
            PrimitiveBuilder.Torus(_torso, "ScarfRing", new Vector3(0f, 0.86f, 0.02f), 0.40f, 0.13f,
                scarfMat, new Vector3(90f, 0f, 0f));
            _scarfTail = PrimitiveBuilder.Group(_torso, "ScarfTail", new Vector3(0.34f, 0.84f, -0.30f));
            PrimitiveBuilder.Ribbon(_scarfTail, "ScarfCloth", new[]
            {
                Vector3.zero, new Vector3(0.10f, -0.06f, -0.42f),
                new Vector3(0.02f, -0.20f, -0.82f), new Vector3(-0.10f, -0.16f, -1.16f)
            }, 0.30f, 0.04f, scarfMat);
            PrimitiveBuilder.Star(_scarfTail, "ScarfStar", new Vector3(-0.10f, -0.16f, -1.18f),
                0.20f, white, new Vector3(0f, 180f, 0f));

            // ---------- Tête ----------
            _head = PrimitiveBuilder.Group(_torso, "Head", new Vector3(0f, 0.92f, 0.04f));
            PrimitiveBuilder.Blob(_head, "Skull", new Vector3(0f, 0.20f, 0f),
                new Vector3(0.86f, 0.80f, 0.78f), fur, Vector3.zero, 0.12f, -0.18f);
            // Crinière givrée (couronne de fourrure claire).
            PrimitiveBuilder.ScallopRing(_head, "Mane", new Vector3(0f, 0.16f, -0.06f),
                0.44f, 0.30f, 11, furPale, 0.92f);
            PrimitiveBuilder.FluffyBall(_head, "ManeTop", new Vector3(0f, 0.58f, -0.10f), 0.52f, furPale, 8);
            PrimitiveBuilder.Teardrop(_head, "HairTuft", new Vector3(0.10f, 0.72f, 0.10f),
                new Vector3(0.24f, 0.44f, 0.24f), furPale, new Vector3(18f, 0f, -22f));
            // Museau + nez + joues.
            PrimitiveBuilder.Blob(_head, "Muzzle", new Vector3(0f, 0.02f, 0.34f),
                new Vector3(0.58f, 0.42f, 0.44f), muzzle, Vector3.zero, 0.1f, -0.1f);
            PrimitiveBuilder.Blob(_head, "Nose", new Vector3(0f, 0.16f, 0.56f),
                new Vector3(0.24f, 0.16f, 0.16f), noseMat);
            for (int s = -1; s <= 1; s += 2)
            {
                PrimitiveBuilder.Sphere(_head, "Cheek", new Vector3(s * 0.34f, 0.02f, 0.34f),
                    new Vector3(0.20f, 0.14f, 0.10f), cheekMat, Vector3.zero, false);
                // Cornes de glace courbées.
                PrimitiveBuilder.Tube(_head, "IceHorn", new[]
                {
                    new Vector3(s * 0.34f, 0.52f, -0.04f), new Vector3(s * 0.58f, 0.74f, -0.10f),
                    new Vector3(s * 0.70f, 1.02f, -0.16f), new Vector3(s * 0.66f, 1.28f, -0.20f)
                }, 0.11f, 0.015f, ice, 9);
                PrimitiveBuilder.Torus(_head, "HornRing", new Vector3(s * 0.50f, 0.66f, -0.08f),
                    0.105f, 0.028f, iceDeep, new Vector3(24f, 0f, s * -38f), false);
                // Oreilles rondes pivotantes.
                Transform ear = PrimitiveBuilder.Group(_head, s < 0 ? "EarL" : "EarR",
                    new Vector3(s * 0.42f, 0.34f, -0.02f));
                PrimitiveBuilder.Sphere(ear, "EarOuter", new Vector3(s * 0.10f, 0.06f, 0f),
                    new Vector3(0.30f, 0.34f, 0.14f), furDark);
                PrimitiveBuilder.Sphere(ear, "EarInner", new Vector3(s * 0.11f, 0.06f, 0.06f),
                    new Vector3(0.18f, 0.22f, 0.08f), cheekMat, Vector3.zero, false);
                if (s < 0) _earL = ear; else _earR = ear;
                // Yeux expressifs + sourcils épais.
                Transform eye = PrimitiveBuilder.Group(_head, s < 0 ? "EyeL" : "EyeR",
                    new Vector3(s * 0.20f, 0.30f, 0.36f));
                PrimitiveBuilder.Sphere(eye, "EyeWhite", Vector3.zero,
                    new Vector3(0.24f, 0.30f, 0.16f), white, Vector3.zero, false);
                PrimitiveBuilder.Sphere(eye, "Pupil", new Vector3(0f, -0.02f, 0.075f),
                    new Vector3(0.11f, 0.15f, 0.06f), pupilMat, Vector3.zero, false);
                PrimitiveBuilder.Sphere(eye, "Glint", new Vector3(0.035f, 0.05f, 0.105f),
                    0.045f, white, false);
                if (s < 0) { _eyeL = eye; _eyeScaleL = eye.localScale; }
                else { _eyeR = eye; _eyeScaleR = eye.localScale; }
                Transform brow = PrimitiveBuilder.Group(_head, s < 0 ? "BrowL" : "BrowR",
                    new Vector3(s * 0.20f, 0.50f, 0.38f));
                PrimitiveBuilder.Capsule(brow, "BrowBar", Vector3.zero, 0.11f, 0.34f,
                    furPale, new Vector3(0f, 0f, 90f), false);
                if (s < 0) _browL = brow; else _browR = brow;
            }
            // Mâchoire + dents rigolotes (2 crocs du bas, dents du haut inégales).
            _jaw = PrimitiveBuilder.Group(_head, "Jaw", new Vector3(0f, -0.10f, 0.16f));
            PrimitiveBuilder.Blob(_jaw, "Chin", new Vector3(0f, -0.10f, 0.14f),
                new Vector3(0.52f, 0.30f, 0.48f), muzzle, Vector3.zero, 0.1f, -0.2f);
            PrimitiveBuilder.FluffyBall(_jaw, "Beard", new Vector3(0f, -0.26f, 0.10f), 0.40f, furPale, 7);
            for (int s = -1; s <= 1; s += 2)
                PrimitiveBuilder.Cone(_jaw, "Fang", new Vector3(s * 0.20f, 0.06f, 0.34f),
                    0.055f, 0.24f, white, new Vector3(-6f, 0f, s * 6f), false);
            PrimitiveBuilder.Cone(_head, "ToothTopL", new Vector3(-0.10f, -0.16f, 0.50f),
                0.05f, 0.20f, white, new Vector3(180f, 0f, 5f), false);
            PrimitiveBuilder.Cone(_head, "ToothTopR", new Vector3(0.13f, -0.14f, 0.50f),
                0.045f, 0.15f, white, new Vector3(180f, 0f, -7f), false);

            // ---------- Bras (épaules -> avant-bras -> grosses mains griffues) ----------
            _armL = BuildArm(-1, fur, furDark, furPale, ice, out _foreL, out _handL);
            _armR = BuildArm(1, fur, furDark, furPale, ice, out _foreR, out _handR);

            // ---------- Jambes (hanches -> tibias -> grands pieds) ----------
            _legL = BuildLeg(-1, fur, furDark, furPale, ice, out _shinL);
            _legR = BuildLeg(1, fur, furDark, furPale, ice, out _shinR);
        }

        private static void BuildGift(Transform parent, Vector3 pos, float size,
            Material box, Material ribbon, Vector3 euler)
        {
            Transform g = PrimitiveBuilder.Group(parent, "StolenGift", pos, euler);
            PrimitiveBuilder.RoundedBox(g, "Box", Vector3.zero,
                new Vector3(size, size * 0.82f, size), size * 0.10f, box);
            PrimitiveBuilder.Box(g, "RibbonA", Vector3.zero,
                new Vector3(size * 1.02f, size * 0.86f, size * 0.22f), ribbon, Vector3.zero, false);
            PrimitiveBuilder.Box(g, "RibbonB", Vector3.zero,
                new Vector3(size * 0.22f, size * 0.86f, size * 1.02f), ribbon, Vector3.zero, false);
            PrimitiveBuilder.Torus(g, "Bow", new Vector3(0f, size * 0.48f, 0f),
                size * 0.16f, size * 0.05f, ribbon, new Vector3(90f, 0f, 0f), false);
        }

        private Transform BuildArm(int side, Material fur, Material furDark,
            Material furPale, Material ice, out Transform forearm, out Transform hand)
        {
            Transform shoulder = PrimitiveBuilder.Group(_torso, side < 0 ? "ArmL" : "ArmR",
                new Vector3(side * 0.56f, 0.66f, 0f));
            PrimitiveBuilder.FluffyBall(shoulder, "ShoulderFur", Vector3.zero, 0.52f, fur, 7);
            PrimitiveBuilder.Capsule(shoulder, "UpperArm", new Vector3(side * 0.05f, -0.28f, 0f),
                0.34f, 0.62f, fur, new Vector3(0f, 0f, side * 6f));
            forearm = PrimitiveBuilder.Group(shoulder, "Forearm",
                new Vector3(side * 0.09f, -0.54f, 0f));
            PrimitiveBuilder.Capsule(forearm, "ForearmMesh", new Vector3(0f, -0.22f, 0f),
                0.40f, 0.56f, furDark);
            PrimitiveBuilder.ScallopRing(forearm, "WristFur", new Vector3(0f, -0.42f, 0f),
                0.20f, 0.17f, 8, furPale, 1f, false);
            hand = PrimitiveBuilder.Group(forearm, "Hand", new Vector3(0f, -0.52f, 0f));
            PrimitiveBuilder.Blob(hand, "Palm", new Vector3(0f, -0.08f, 0.02f),
                new Vector3(0.40f, 0.42f, 0.36f), furDark, Vector3.zero, 0.1f, -0.1f);
            // Trois doigts griffus + pouce (griffes de glace, pas effrayantes).
            for (int i = -1; i <= 1; i++)
            {
                PrimitiveBuilder.Capsule(hand, "Finger",
                    new Vector3(i * 0.13f, -0.32f, 0.05f), 0.13f, 0.30f, furDark,
                    new Vector3(14f, 0f, i * -8f));
                PrimitiveBuilder.Cone(hand, "Claw",
                    new Vector3(i * 0.15f, -0.50f, 0.10f), 0.045f, 0.20f, ice,
                    new Vector3(168f, 0f, i * -8f), false);
            }
            PrimitiveBuilder.Capsule(hand, "Thumb",
                new Vector3(-side * 0.20f, -0.20f, 0.08f), 0.12f, 0.26f, furDark,
                new Vector3(10f, 0f, side * 42f));
            return shoulder;
        }

        private Transform BuildLeg(int side, Material fur, Material furDark,
            Material furPale, Material ice, out Transform shin)
        {
            Transform hip = PrimitiveBuilder.Group(_hips, side < 0 ? "LegL" : "LegR",
                new Vector3(side * 0.28f, -0.10f, 0f));
            PrimitiveBuilder.Capsule(hip, "Thigh", new Vector3(0f, -0.24f, 0f),
                0.44f, 0.58f, fur);
            shin = PrimitiveBuilder.Group(hip, "Shin", new Vector3(0f, -0.48f, 0f));
            PrimitiveBuilder.Capsule(shin, "ShinMesh", new Vector3(0f, -0.20f, -0.02f),
                0.34f, 0.52f, furDark);
            PrimitiveBuilder.ScallopRing(shin, "AnkleFur", new Vector3(0f, -0.40f, 0f),
                0.19f, 0.16f, 8, furPale, 1f, false);
            // Grand pied plat + orteils griffus.
            PrimitiveBuilder.Blob(shin, "Foot", new Vector3(0f, -0.50f, 0.12f),
                new Vector3(0.42f, 0.24f, 0.66f), furDark, Vector3.zero, 0.15f, -0.25f);
            for (int i = -1; i <= 1; i++)
            {
                PrimitiveBuilder.Sphere(shin, "Toe", new Vector3(i * 0.14f, -0.54f, 0.42f),
                    0.17f, furDark, false);
                PrimitiveBuilder.Cone(shin, "ToeClaw", new Vector3(i * 0.14f, -0.56f, 0.56f),
                    0.04f, 0.16f, ice, new Vector3(96f, 0f, 0f), false);
            }
            return hip;
        }

        // ============================================================
        // Animation procédurale. Retourne 0/1 quand un pied frappe le
        // sol (gauche/droit), sinon -1.
        // ============================================================
        public int Tick(float dt, ChaserAnimParams p)
        {
            if (Root == null || dt <= 0f) return -1;
            _time += dt;
            float threat = Mathf.Clamp01(p.Threat01);
            float capture = Mathf.Clamp01(p.Capture01);
            float celebrate = Mathf.Clamp01(p.Celebrate01);
            float roar = Mathf.Clamp01(p.Roar01);
            float air = Mathf.Clamp01(p.Air01);
            float slide = Mathf.Clamp01(p.Slide01);
            float reach = Mathf.Clamp01(threat * 0.85f + capture) * (1f - celebrate);

            int step = -1;
            float runBlend = p.Running ? (1f - air) * (1f - slide) * (1f - celebrate) : 0f;
            if (p.Running)
            {
                float freq = 1.85f + p.Speed01 * 1.15f + threat * 0.45f; // foulées/s, lourdes
                float prev = RunPhase;
                RunPhase += dt * freq * Mathf.PI * 2f;
                // Un pas à chaque demi-cycle (sinus qui croise 0 en descendant).
                int prevHalf = Mathf.FloorToInt(prev / Mathf.PI);
                int half = Mathf.FloorToInt(RunPhase / Mathf.PI);
                if (half != prevHalf && runBlend > 0.4f)
                {
                    int side = half & 1;
                    if (side != _lastStepSide) { step = side; _lastStepSide = side; }
                }
            }
            float ph = RunPhase;
            float sin = Mathf.Sin(ph), cos = Mathf.Cos(ph);
            float breathe = Mathf.Sin(_time * 2.3f);

            // ---- Hanches : rebond lourd, roulis, penché en avant ----
            float bob = runBlend * (-0.055f + Mathf.Abs(cos) * 0.11f)
                      + celebrate * Mathf.Abs(Mathf.Sin(_time * 6.2f)) * 0.24f
                      - slide * 0.46f + air * 0.05f;
            _hips.localPosition = _hipsBase + new Vector3(
                runBlend * sin * 0.045f, bob, 0f);
            float hipsPitch = 10f + reach * 12f + capture * 10f - slide * 30f
                            - roar * 8f + runBlend * cos * 3.5f;
            _hips.localRotation = Quaternion.Euler(
                hipsPitch,
                runBlend * sin * 7f,
                runBlend * sin * 6.5f + p.LeanX);
            _torso.localScale = Vector3.one * (1f + breathe * 0.016f + roar * 0.05f);
            _torso.localRotation = Quaternion.Euler(
                runBlend * Mathf.Sin(ph * 2f) * 2.5f - roar * 6f,
                runBlend * -sin * 9f, 0f);

            // ---- Tête : bob, rugissement, regard menaçant mais comique ----
            _head.localRotation = Quaternion.Euler(
                -6f + runBlend * Mathf.Sin(ph * 2f + 0.7f) * 5f
                - roar * 22f + capture * 16f - celebrate * 10f,
                runBlend * sin * 5f + celebrate * Mathf.Sin(_time * 3.1f) * 12f,
                runBlend * -sin * 4f + celebrate * Mathf.Sin(_time * 6.2f) * 6f);
            _jaw.localRotation = Quaternion.Euler(
                4f + roar * 30f + capture * 14f + celebrate * 10f
                + runBlend * (0.5f + 0.5f * Mathf.Sin(ph * 2f)) * 5f, 0f, 0f);
            float browAngle = 6f + threat * 26f + roar * 14f - celebrate * 10f;
            _browL.localRotation = Quaternion.Euler(0f, 0f, -browAngle);
            _browR.localRotation = Quaternion.Euler(0f, 0f, browAngle);
            // Clignement.
            _blinkTimer -= dt;
            if (_blinkTimer <= 0f) { _blinkTimer = 1.8f + Mathf.Abs(Mathf.Sin(_time * 7.3f)) * 2.4f; _blink01 = 1f; }
            _blink01 = Mathf.Max(0f, _blink01 - dt * 7f);
            float eyeY = 1f - Mathf.Sin(Mathf.Clamp01(_blink01) * Mathf.PI) * 0.88f;
            _eyeL.localScale = new Vector3(_eyeScaleL.x, _eyeScaleL.y * eyeY, _eyeScaleL.z);
            _eyeR.localScale = new Vector3(_eyeScaleR.x, _eyeScaleR.y * eyeY, _eyeScaleR.z);
            float earFlop = runBlend * Mathf.Sin(ph * 2f - 0.8f) * 14f + roar * -18f;
            _earL.localRotation = Quaternion.Euler(earFlop, 0f, 10f + threat * 8f);
            _earR.localRotation = Quaternion.Euler(earFlop, 0f, -10f - threat * 8f);

            // ---- Bras : balancement -> bras tendus qui attrapent ----
            PoseArm(_armL, _foreL, _handL, -1, ph, runBlend, reach, air, slide, capture, celebrate, roar);
            PoseArm(_armR, _foreR, _handR, 1, ph + Mathf.PI, runBlend, reach, air, slide, capture, celebrate, roar);

            // ---- Jambes : foulée lourde / tuck / glissade ----
            PoseLeg(_legL, _shinL, ph, runBlend, air, slide, celebrate);
            PoseLeg(_legR, _shinR, ph + Mathf.PI, runBlend, air, slide, celebrate);

            // ---- Accessoires en retard élastique (sac, queue, écharpe) ----
            _sack.localPosition = _sackBase + new Vector3(
                runBlend * Mathf.Sin(ph - 0.9f) * 0.05f,
                runBlend * Mathf.Sin(ph * 2f - 1.1f) * 0.055f
                + celebrate * Mathf.Abs(Mathf.Sin(_time * 6.2f - 0.6f)) * 0.10f, 0f);
            _sack.localRotation = Quaternion.Euler(
                runBlend * Mathf.Sin(ph * 2f - 1.0f) * 7f - capture * 8f,
                runBlend * Mathf.Sin(ph - 0.8f) * 9f,
                runBlend * Mathf.Sin(ph - 0.7f) * 8f);
            _tail.localRotation = Quaternion.Euler(
                -8f + runBlend * Mathf.Sin(ph * 2f - 1.2f) * 10f,
                Mathf.Sin(_time * (2.2f + threat * 3f)) * (16f + celebrate * 22f), 0f);
            _scarfTail.localRotation = Quaternion.Euler(
                -14f - p.Speed01 * 22f + Mathf.Sin(_time * 5.3f) * 7f,
                Mathf.Sin(_time * 3.7f) * 12f, Mathf.Sin(_time * 4.4f) * 8f);
            return step;
        }

        private void PoseArm(Transform arm, Transform forearm, Transform hand, int side,
            float phase, float runBlend, float reach, float air, float slide,
            float capture, float celebrate, float roar)
        {
            float swing = Mathf.Sin(phase) * 40f * runBlend;
            // Pose de base (balancement) -> pose "j'attrape !" (bras tendus).
            float graspWiggle = Mathf.Sin(_time * 12f + side * 1.7f) * 9f * reach;
            float shoulderX = Mathf.Lerp(swing - 6f, -82f + graspWiggle, reach);
            float shoulderZ = side * Mathf.Lerp(13f, 20f, reach);
            shoulderX = Mathf.Lerp(shoulderX, -118f, air * 0.7f);          // bras levés en saut
            shoulderZ = Mathf.Lerp(shoulderZ, side * 42f, air * 0.7f);
            shoulderX = Mathf.Lerp(shoulderX, 34f, slide);                 // bras en arrière
            shoulderX = Mathf.Lerp(shoulderX, -168f + Mathf.Sin(_time * 6.2f + side) * 14f, celebrate);
            shoulderZ = Mathf.Lerp(shoulderZ, side * 26f, celebrate);
            shoulderX = Mathf.Lerp(shoulderX, -52f, roar * (1f - capture));
            shoulderZ = Mathf.Lerp(shoulderZ, side * 58f, roar * (1f - capture));
            // Capture : les bras se referment vers l'intérieur, autour du héros.
            shoulderX = Mathf.Lerp(shoulderX, -96f, capture);
            shoulderZ = Mathf.Lerp(shoulderZ, -side * 16f, capture);
            arm.localRotation = Quaternion.Euler(shoulderX, 0f, shoulderZ);

            float elbow = -18f - runBlend * (0.5f + 0.5f * Mathf.Sin(phase - 0.8f)) * 34f;
            elbow = Mathf.Lerp(elbow, -26f + graspWiggle * 1.4f, reach);
            elbow = Mathf.Lerp(elbow, -64f, capture);                       // referme l'étreinte
            elbow = Mathf.Lerp(elbow, -30f, celebrate);
            forearm.localRotation = Quaternion.Euler(elbow, side * reach * 10f, 0f);
            hand.localRotation = Quaternion.Euler(
                -10f + graspWiggle * 1.8f - capture * 30f, 0f, side * reach * 12f);
        }

        private void PoseLeg(Transform leg, Transform shin, float phase,
            float runBlend, float air, float slide, float celebrate)
        {
            float hipX = Mathf.Sin(phase) * 44f * runBlend;
            float knee = Mathf.Max(0f, -Mathf.Sin(phase - 0.7f)) * 58f * runBlend + 6f;
            hipX = Mathf.Lerp(hipX, -52f, air);                            // jambes repliées
            knee = Mathf.Lerp(knee, 78f, air);
            hipX = Mathf.Lerp(hipX, -74f, slide);                          // jambes devant
            knee = Mathf.Lerp(knee, 12f, slide);
            float hop = celebrate * Mathf.Sin(_time * 6.2f) * 16f;
            hipX = Mathf.Lerp(hipX, hop, celebrate);
            knee = Mathf.Lerp(knee, 26f, celebrate);
            leg.localRotation = Quaternion.Euler(hipX, 0f, 0f);
            shin.localRotation = Quaternion.Euler(knee, 0f, 0f);
        }


        private static void BuildSackBody(Transform parent, Material mat)
        {
            Vector2[] profile =
            {
                new Vector2(0.02f, -0.52f), new Vector2(0.34f, -0.48f),
                new Vector2(0.52f, -0.30f), new Vector2(0.58f, -0.02f),
                new Vector2(0.52f, 0.26f), new Vector2(0.38f, 0.44f),
                new Vector2(0.30f, 0.50f)
            };
            PrimitiveBuilder.Lathe(parent, "SackBody", Vector3.zero, profile, mat,
                Vector3.zero, 22, true, new Vector3(1f, 1f, 0.88f));
        }

        public void SetVisible(bool visible)
        {
            if (Root != null && Root.gameObject.activeSelf != visible)
                Root.gameObject.SetActive(visible);
        }
    }
}
