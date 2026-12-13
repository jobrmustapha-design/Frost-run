// FROST RUN V2.0 — CharacterShowcase (Editor uniquement).
// Produit les captures de validation DA personnages dans
// docs/playtest/showcase/ : pour chaque héros + Givre (poursuivant) :
// face, profil, dos, gros plan visage, course, et gros plans d'expressions
// (joie, peur, déterminé, hurt) pour les héros.
// Lancement batchmode :
//   Unity -batchmode -quit -projectPath . \
//     -executeMethod PereNoelDash.Editor.CharacterShowcase.CaptureAll
// Filtre optionnel : variable d'environnement SHOWCASE_ONLY=niko,zia,...
// (noms en minuscules : niko, santa, zia, kai, amira, givre).
// Aucun Play Mode requis : HeroAnimator.Simulate(dt) pose les héros,
// ChaserModel.Tick(dt, params) pose Givre, rendu via RenderTexture.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PereNoelDash.Editor
{
    public static class CharacterShowcase
    {
        private const int Width = 900;
        private const int Height = 1100;

        [MenuItem("Frost Run/Showcase personnages (captures DA)")]
        public static void CaptureAllMenu() { CaptureAll(); }

        public static void CaptureAll()
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            string outDir = Path.Combine(root, "docs", "playtest", "showcase");
            Directory.CreateDirectory(outDir);
            string filter = Environment.GetEnvironmentVariable("SHOWCASE_ONLY");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = BuildStage();

            CharacterId[] heroes =
            {
                CharacterId.Niko, CharacterId.Santa, CharacterId.Zia,
                CharacterId.Kai, CharacterId.Amira
            };
            foreach (CharacterId id in heroes)
            {
                string slug = id.ToString().ToLowerInvariant();
                if (!Wanted(filter, slug)) continue;
                CaptureHero(cam, outDir, id, slug);
            }
            if (Wanted(filter, "givre")) CaptureGivre(cam, outDir);
            // Portraits UI fidèles (HeroPortraitProvider) : 5 héros x 3 skins,
            // fond transparent — preuve que chaque héros a SON portrait.
            foreach (CharacterId id in heroes)
            {
                string slug = id.ToString().ToLowerInvariant();
                if (!Wanted(filter, slug)) continue;
                for (int skin = 0; skin < 3; skin++)
                {
                    Texture2D portrait = HeroPortraitProvider.GetPortrait(id, skin, 512);
                    string file = skin == 0
                        ? "portrait-" + slug + ".png"
                        : "portrait-" + slug + "-skin" + skin + ".png";
                    File.WriteAllBytes(Path.Combine(outDir, file), portrait.EncodeToPNG());
                }
                Debug.Log("[Showcase] portrait " + slug + " OK");
            }
            Debug.Log("[Showcase] Captures écrites dans " + outDir);
        }

        private static bool Wanted(string filter, string slug)
        {
            if (string.IsNullOrEmpty(filter)) return true;
            foreach (string part in filter.Split(','))
                if (part.Trim().ToLowerInvariant() == slug) return true;
            return false;
        }

        // ---------- scène de présentation ----------
        private static Camera BuildStage()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.68f, 0.82f);
            RenderSettings.fog = false;

            GameObject camGo = new GameObject("ShowcaseCamera");
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.10f, 0.16f, 0.32f);
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 60f;

            // Lumière principale chaude (type soleil de fin de journée).
            GameObject sun = new GameObject("Sun");
            Light sunLight = sun.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = new Color(1f, 0.93f, 0.82f);
            sunLight.intensity = 2.6f;
            sunLight.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

            // Remplissage froid côté caméra + contre-jour cyan (lisibilité dos).
            GameObject fill = new GameObject("Fill");
            Light fillLight = fill.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.75f, 0.85f, 1f);
            fillLight.intensity = 0.85f;
            fill.transform.rotation = Quaternion.Euler(18f, 155f, 0f);

            GameObject rim = new GameObject("Rim");
            Light rimLight = rim.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(0.45f, 0.85f, 1f);
            rimLight.intensity = 1.1f;
            rim.transform.rotation = Quaternion.Euler(30f, 35f, 0f);

            // Sol neigeux + podium doux sous le personnage.
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ground.name = "Ground";
            ground.transform.position = new Vector3(0f, -0.26f, 0f);
            ground.transform.localScale = new Vector3(9f, 0.25f, 9f);
            ground.GetComponent<MeshRenderer>().sharedMaterial =
                MaterialLibrary.GetSnow(DesignSystem.Hex(0xDCEBFA));
            Collider col = ground.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            return cam;
        }

        // ---------- héros ----------
        private static void CaptureHero(Camera cam, string outDir, CharacterId id, string slug)
        {
            GameObject hero = HeroFactory.Create(id, 0);
            hero.transform.position = Vector3.zero;
            HideParticles(hero);
            HeroAnimator anim = hero.GetComponent<HeroAnimator>();

            // Face : présentation signature douce, expression sourire.
            anim.PlayPresent();
            anim.SetExpression(HeroExpression.Smile);
            Step(anim, 0.55f);
            hero.transform.localRotation = Quaternion.identity;
            Shoot(cam, outDir, slug + "-face.png",
                new Vector3(0f, 1.02f, 3.55f), new Vector3(0f, 0.92f, 0f));

            // Profil (face vers la gauche de l'image).
            hero.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Shoot(cam, outDir, slug + "-profil.png",
                new Vector3(0f, 1.02f, 3.55f), new Vector3(0f, 0.92f, 0f));

            // Dos (vue caméra de gameplay).
            hero.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Shoot(cam, outDir, slug + "-dos.png",
                new Vector3(0f, 1.06f, 3.55f), new Vector3(0f, 0.94f, 0f));

            // Gros plan visage + expressions.
            hero.transform.localRotation = Quaternion.identity;
            anim.PlayIdle();
            string[] exprNames = { "visage", "joie", "peur", "determine", "hurt" };
            HeroExpression[] exprs =
            {
                HeroExpression.Smile, HeroExpression.Joy, HeroExpression.Fear,
                HeroExpression.Determined, HeroExpression.Hurt
            };
            for (int i = 0; i < exprs.Length; i++)
            {
                anim.SetExpression(exprs[i]);
                Step(anim, 0.45f);
                Shoot(cam, outDir, slug + "-" + exprNames[i] + ".png",
                    new Vector3(0.14f, 1.55f, 1.62f), new Vector3(0f, 1.45f, 0f));
            }
            anim.ClearExpression();

            // Course (vue 3/4 avant, foulée ample).
            anim.PlayRun();
            Step(anim, 0.83f);
            hero.transform.localRotation = Quaternion.Euler(0f, -24f, 0f);
            Shoot(cam, outDir, slug + "-course.png",
                new Vector3(0f, 1.05f, 3.45f), new Vector3(0f, 0.92f, 0f));

            UnityEngine.Object.DestroyImmediate(hero);
            Debug.Log("[Showcase] " + slug + " OK");
        }

        // ---------- Givre (poursuivant) ----------
        private static void CaptureGivre(Camera cam, string outDir)
        {
            GameObject holder = new GameObject("GivreHolder");
            ChaserModel givre = ChaserModel.Build(holder.transform);
            HideParticles(holder);

            ChaserAnimParams idle = new ChaserAnimParams { Running = false, Threat01 = 0.25f };
            for (int i = 0; i < 40; i++) givre.Tick(1f / 60f, idle);
            Shoot(cam, outDir, "givre-face.png",
                new Vector3(0f, 1.55f, 5.1f), new Vector3(0f, 1.35f, 0f));
            holder.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Shoot(cam, outDir, "givre-profil.png",
                new Vector3(0f, 1.55f, 5.1f), new Vector3(0f, 1.35f, 0f));
            holder.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Shoot(cam, outDir, "givre-dos.png",
                new Vector3(0f, 1.60f, 5.1f), new Vector3(0f, 1.38f, 0f));
            holder.transform.localRotation = Quaternion.identity;
            Shoot(cam, outDir, "givre-visage.png",
                new Vector3(0.18f, 2.30f, 2.25f), new Vector3(0f, 2.10f, 0f));

            // Rugissement (expression signature, mâchoire ouverte).
            ChaserAnimParams roar = new ChaserAnimParams
            { Running = false, Threat01 = 0.6f, Roar01 = 1f, Rage01 = 0.35f };
            for (int i = 0; i < 40; i++) givre.Tick(1f / 60f, roar);
            Shoot(cam, outDir, "givre-rugissement.png",
                new Vector3(0.15f, 2.25f, 1.95f), new Vector3(0f, 2.10f, 0f));

            // Course menaçante 3/4.
            ChaserAnimParams run = new ChaserAnimParams
            { Running = true, Speed01 = 0.8f, Threat01 = 0.75f };
            for (int i = 0; i < 55; i++) givre.Tick(1f / 60f, run);
            holder.transform.localRotation = Quaternion.Euler(0f, -22f, 0f);
            Shoot(cam, outDir, "givre-course.png",
                new Vector3(0f, 1.55f, 5.0f), new Vector3(0f, 1.32f, 0f));

            UnityEngine.Object.DestroyImmediate(holder);
            Debug.Log("[Showcase] givre OK");
        }

        // ---------- utilitaires ----------
        private static void Step(HeroAnimator anim, float seconds)
        {
            int steps = Mathf.RoundToInt(seconds * 60f);
            for (int i = 0; i < steps; i++) anim.Simulate(1f / 60f);
        }

        private static void HideParticles(GameObject root)
        {
            foreach (ParticleSystem ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ParticleSystemRenderer r = ps.GetComponent<ParticleSystemRenderer>();
                if (r != null) r.enabled = false;
            }
        }

        private static void Shoot(Camera cam, string outDir, string file,
            Vector3 camPos, Vector3 lookAt)
        {
            cam.transform.position = camPos;
            cam.transform.LookAt(lookAt);
            RenderTexture rt = new RenderTexture(Width, Height, 24,
                RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(outDir, file), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
