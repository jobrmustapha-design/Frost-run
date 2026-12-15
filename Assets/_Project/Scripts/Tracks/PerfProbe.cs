// SONDE TEMPORAIRE 1.3.0 (à supprimer avant intégration) : mesure
// renderers actifs / draw calls estimés / triangles par système pendant
// une course réelle, activée par l'argument -perfprobe [label].
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace PereNoelDash
{
    public class PerfProbe : MonoBehaviour
    {
        private string _label = "probe";
        private string _outDir;

        private class Cat
        {
            public int Renderers;
            public int DrawCalls;
            public int ShadowCasters;
            public long Triangles;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            // PRODUCTION Android/iOS : directeur QA fermé, même si
            // l'argument est injecté via l'intent de lancement.
            if (!EnvironmentConfig.QaAutomationAllowed) return;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-perfprobe")
                {
                    var go = new GameObject("PerfProbe");
                    DontDestroyOnLoad(go);
                    var probe = go.AddComponent<PerfProbe>();
                    if (i + 1 < args.Length && !args[i + 1].StartsWith("-"))
                        probe._label = args[i + 1];
                    return;
                }
            }
        }

        private IEnumerator Start()
        {
            _outDir = Path.Combine(Application.persistentDataPath, "playtest");
            Directory.CreateDirectory(_outDir);
            Application.runInBackground = true;
            yield return new WaitForSecondsRealtime(2f);
            var game = GameManager.Instance;
            if (game == null) { Debug.LogError("[PerfProbe] GameManager absent"); Quit(); yield break; }
            if (game.Characters != null)
            {
                game.Characters.GrantCharacter(CharacterId.Niko, false);
                game.Characters.TrySelectCharacter(CharacterId.Niko, -1, false);
            }
            game.StartRun();
            float waited = 0f;
            while (game.State != GameState.Playing && waited < 40f)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                waited += 0.1f;
            }
            Debug.Log("[PerfProbe] course demarree state=" + game.State);

            // Échantillons pendant ~14 s réelles (invincibilité renouvelée).
            var totals = new List<int>();
            string lastReport = "";
            string maxReport = "";
            int maxTotal = -1;
            float nextInvincible = 0f;
            for (int s = 0; s < 28; s++)
            {
                yield return new WaitForSecondsRealtime(0.5f);
                if (Time.time >= nextInvincible && PowerUpManager.Instance != null &&
                    game.State == GameState.Playing)
                {
                    PowerUpManager.Instance.Activate(FrostPowerUpType.Invincibility);
                    nextInvincible = Time.time + 5f;
                }
                int total;
                lastReport = Snapshot(game, s, out total);
                totals.Add(total);
                if (total > maxTotal) { maxTotal = total; maxReport = lastReport; }
                if (s == 10) Capture("perf-" + _label + "-gameplay");
            }
            totals.Sort();
            int median = totals.Count > 0 ? totals[totals.Count / 2] : 0;
            Debug.Log("[PerfProbe] qualite palier=" + AdaptiveQuality.Tier +
                      " particules=" + AdaptiveQuality.ParticleScale +
                      " cull=" + AdaptiveQuality.CullDistance +
                      " farCull=" + AdaptiveQuality.FarCullDistance +
                      " palette=" + EnvironmentMeshMerger.PaletteMaterialCount);
            Debug.Log("[PerfProbe] RESUME label=" + _label +
                      " echantillons=" + totals.Count +
                      " drawCallsEstimes median=" + median +
                      " max=" + maxTotal +
                      " distance=" + game.Distance.ToString("F0"));
            Debug.Log("[PerfProbe] SNAPSHOT-MAX\n" + maxReport);
            Debug.Log("[PerfProbe] SNAPSHOT-DERNIER\n" + lastReport);
            File.WriteAllText(Path.Combine(_outDir, "perfprobe-" + _label + ".txt"),
                "median=" + median + " max=" + maxTotal + "\nMAX:\n" + maxReport +
                "\nDERNIER:\n" + lastReport);

            // Capture tempête (polish fog) puis fin.
            if (PowerUpManager.Instance != null && game.State == GameState.Playing)
            {
                PowerUpManager.Instance.ForceWorldEvent(WorldEventType.Snowstorm);
                yield return new WaitForSecondsRealtime(2.5f);
                yield return CaptureNamed("perf-" + _label + "-storm");
                int t;
                Debug.Log("[PerfProbe] SNAPSHOT-TEMPETE\n" + Snapshot(game, 99, out t));
            }
            yield return new WaitForSecondsRealtime(0.5f);
            Quit();
        }

        private string Snapshot(GameManager game, int index, out int totalDrawCalls)
        {
            var cats = new Dictionary<string, Cat>();
            var materials = new HashSet<int>();
            var meshes = new HashSet<int>();
            int active = 0, inactive = 0, shadowCasters = 0, shadowNear = 0;
            long triangles = 0;
            int particleSystems = 0, particlesAlive = 0;

            Renderer[] renderers = FindObjectsByType<Renderer>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                if (!r.enabled || !r.gameObject.activeInHierarchy)
                {
                    inactive++;
                    continue;
                }
                active++;
                string cat = Categorize(r);
                Cat c;
                if (!cats.TryGetValue(cat, out c)) { c = new Cat(); cats[cat] = c; }
                int submeshes = 1;
                if (r.sharedMaterials != null && r.sharedMaterials.Length > 0)
                    submeshes = r.sharedMaterials.Length;
                c.Renderers++;
                c.DrawCalls += submeshes;
                foreach (Material m in r.sharedMaterials)
                    if (m != null) materials.Add(m.GetInstanceID());

                long tris = 0;
                var mf = r.GetComponent<MeshFilter>();
                var smr = r as SkinnedMeshRenderer;
                Mesh mesh = mf != null ? mf.sharedMesh :
                    (smr != null ? smr.sharedMesh : null);
                if (mesh != null)
                {
                    meshes.Add(mesh.GetInstanceID());
                    tris = mesh.triangles.Length / 3;
                }
                var psr = r as ParticleSystemRenderer;
                if (psr != null)
                {
                    var ps = r.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        particleSystems++;
                        particlesAlive += ps.particleCount;
                        tris = ps.particleCount * 2L;
                    }
                }
                c.Triangles += tris;
                triangles += tris;

                if (r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    c.ShadowCasters++;
                    shadowCasters++;
                    if (r.transform.position.z < 55f) shadowNear++;
                }
            }

            var sb = new StringBuilder();
            totalDrawCalls = 0;
            var keys = new List<string>(cats.Keys);
            keys.Sort((a, b) => cats[b].DrawCalls.CompareTo(cats[a].DrawCalls));
            foreach (string k in keys)
            {
                Cat c = cats[k];
                totalDrawCalls += c.DrawCalls;
                sb.AppendLine(string.Format(
                    "  {0,-22} renderers={1,4} drawCalls={2,4} ombres={3,4} tris={4}",
                    k, c.Renderers, c.DrawCalls, c.ShadowCasters, c.Triangles));
            }
            sb.AppendLine(string.Format(
                "  TOTAL renderersActifs={0} inactifsPool={1} drawCallsEstimes={2} " +
                "shadowCasters={3} (z<55: {4}) tris={5} materiauxDistincts={6} " +
                "meshesDistincts={7} particleSystems={8} particulesVivantes={9} " +
                "distance={10:F0} fog={11:F0}-{12:F0}",
                active, inactive, totalDrawCalls, shadowCasters, shadowNear,
                triangles, materials.Count, meshes.Count, particleSystems,
                particlesAlive, game.Distance,
                RenderSettings.fogStartDistance, RenderSettings.fogEndDistance));
            Debug.Log("[PerfProbe] snapshot " + index + " drawCalls=" +
                      totalDrawCalls + " renderers=" + active);
            return sb.ToString();
        }

        private static string Categorize(Renderer r)
        {
            if (r is ParticleSystemRenderer) return "particules";
            Transform t = r.transform;
            bool inSegment = false, anim = false;
            string rootName = "";
            for (Transform p = t; p != null; p = p.parent)
            {
                string n = p.name;
                if (n.StartsWith("Anim_")) anim = true;
                if (n.StartsWith("Segment_")) inSegment = true;
                if (p.parent == null) rootName = n;
                if (p.GetComponent<ObstacleView>() != null)
                {
                    var view = p.GetComponent<ObstacleView>();
                    return view.Motion == ObstacleMotion.IncomingTrain
                        ? "obstacles-train" : "obstacles";
                }
                if (p.GetComponent<CollectibleView>() != null)
                    return "collectibles";
            }
            if (inSegment)
            {
                if (anim) return "decor-anime";
                if (r.name.StartsWith("MergedFar_")) return "decor-far";
                if (r.name.StartsWith("MergedDetail_")) return "decor-detail";
                if (r.name.StartsWith("Merged_")) return "decor-fusionne";
                if (r.GetComponent<TextMesh>() != null) return "decor-labels";
                return "decor-nonfusionne";
            }
            string rn = rootName.ToLowerInvariant();
            if (rn.Contains("player") || rn.Contains("hero") || rn.Contains("niko") ||
                rn.Contains("character")) return "personnage-joueur";
            if (rn.Contains("chaser") || rn.Contains("givre") || rn.Contains("poursuiv"))
                return "personnage-poursuivant";
            if (rn.Contains("sky") || rn.Contains("aurora") || rn.Contains("moon") ||
                rn.Contains("star") || rn.Contains("ciel")) return "ciel";
            if (rn.Contains("canvas") || rn.Contains("ui")) return "ui";
            if (rn.Contains("zone") || rn.Contains("sign") || rn.Contains("marker"))
                return "zones-panneaux";
            return "autre:" + rootName;
        }

        private void Capture(string label)
        {
            ScreenCapture.CaptureScreenshot(
                Path.Combine(_outDir, "0000_" + label + ".png"));
        }

        private IEnumerator CaptureNamed(string label)
        {
            yield return new WaitForEndOfFrame();
            Capture(label);
            yield return new WaitForEndOfFrame();
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
