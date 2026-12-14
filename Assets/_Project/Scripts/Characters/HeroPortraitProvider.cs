using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Portraits fidèles des 5 héros, rendus depuis les modèles 3D refaits
    /// (HeroFactory) — remplace l'ancien avatar générique « Père Noël
    /// recoloré » de l'UI. Chaque portrait montre le vrai personnage :
    /// Niko parka turquoise/écharpe rouge, Santa barbe/bonnet, Zia
    /// couettes lilas/lunettes cyan, Kai safari/jumelles, Amira rousse/
    /// lunettes sur la tête.
    ///
    /// Usage UI (sélection, boutique, HUD, game over, dashboard) :
    ///   image.sprite = HeroPortraitProvider.GetPortraitSprite("zia", skin);
    ///   image.sprite = HeroPortraitProvider.GetPortraitSprite(CharacterId.Zia, 0);
    /// Le rendu est fait une seule fois par (héros, skin, taille) puis mis
    /// en cache ; fond transparent, cadrage tête + épaules, pose de
    /// présentation, expression sourire. Fonctionne en Play Mode et en
    /// Editor (le showcase DA génère les PNG de contrôle avec cette API).
    /// </summary>
    public static class HeroPortraitProvider
    {
        private const int PortraitLayer = 31;

        private static readonly Dictionary<string, Texture2D> Cache =
            new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> SpriteCache =
            new Dictionary<string, Sprite>();

        /// <summary>Convertit l'id texte UI ("niko", "zia", "kai", "amira", "santa").</summary>
        public static bool TryParseId(string id, out CharacterId character)
        {
            character = CharacterId.Niko;
            if (string.IsNullOrEmpty(id)) return false;
            switch (id.Trim().ToLowerInvariant())
            {
                case "niko": character = CharacterId.Niko; return true;
                case "zia": character = CharacterId.Zia; return true;
                case "kai": character = CharacterId.Kai; return true;
                case "amira": character = CharacterId.Amira; return true;
                case "santa": character = CharacterId.Santa; return true;
                default: return false;
            }
        }

        public static Sprite GetPortraitSprite(string id, int skinIndex = 0, int size = 512)
        {
            return TryParseId(id, out CharacterId character)
                ? GetPortraitSprite(character, skinIndex, size)
                : null;
        }

        public static Sprite GetPortraitSprite(CharacterId character, int skinIndex = 0,
            int size = 512)
        {
            return GetPortraitSprite(character, skinIndex, size, HeroExpression.Smile);
        }

        /// <summary>
        /// Portrait EXPRESSIF (V3 réactions HUD) : même cadrage, expression
        /// forcée (Joy = grand rire, Fear = bouche « O » + sourcils relevés,
        /// Determined = sourcils froncés de champion). Rendu une fois par
        /// (héros, skin, taille, expression) puis caché : les réactions HUD
        /// ne paient le rendu qu'à la première apparition de chaque émotion.
        /// </summary>
        public static Sprite GetPortraitSprite(CharacterId character, int skinIndex,
            int size, HeroExpression expression)
        {
            string key = Key(character, skinIndex, size, expression);
            if (SpriteCache.TryGetValue(key, out Sprite sprite) && sprite != null)
                return sprite;
            Texture2D texture = GetPortrait(character, skinIndex, size, expression);
            if (texture == null) return null;
            sprite = Sprite.Create(texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "Portrait_" + key;
            SpriteCache[key] = sprite;
            return sprite;
        }

        public static Texture2D GetPortrait(string id, int skinIndex = 0, int size = 512)
        {
            return TryParseId(id, out CharacterId character)
                ? GetPortrait(character, skinIndex, size)
                : null;
        }

        public static Texture2D GetPortrait(CharacterId character, int skinIndex = 0,
            int size = 512)
        {
            return GetPortrait(character, skinIndex, size, HeroExpression.Smile);
        }

        public static Texture2D GetPortrait(CharacterId character, int skinIndex,
            int size, HeroExpression expression)
        {
            size = Mathf.Clamp(size, 64, 1024);
            string key = Key(character, skinIndex, size, expression);
            if (Cache.TryGetValue(key, out Texture2D cached) && cached != null)
                return cached;
            Texture2D texture = Render(character, skinIndex, size, expression);
            if (texture != null) Cache[key] = texture;
            return texture;
        }

        private static string Key(CharacterId character, int skinIndex, int size,
            HeroExpression expression = HeroExpression.Smile)
        {
            int skin = ((skinIndex % 3) + 3) % 3;
            // V4 : le portrait montre la tenue/accessoires effectifs
            // (HeroFactory.Create les applique) — la clé les inclut,
            // sinon un équipement laisserait un portrait périmé en cache.
            string wardrobe = WardrobeCatalog.EffectiveOutfit(character).Id;
            foreach (AccessoryDefinition acc in
                     WardrobeCatalog.EffectiveAccessories(character))
                wardrobe += "+" + acc.Id;
            return character + "_" + skin + "_" + size + "_" + wardrobe +
                   (expression == HeroExpression.Smile ? "" : "_" + expression);
        }

        private static Texture2D Render(CharacterId character, int skinIndex, int size,
            HeroExpression expression = HeroExpression.Smile)
        {
            GameObject stage = new GameObject("HeroPortraitStage");
            stage.hideFlags = HideFlags.HideAndDontSave;
            // Loin de la scène de jeu : aucun objet du niveau dans le cadre.
            stage.transform.position = new Vector3(0f, -200f, 0f);
            try
            {
                GameObject hero = HeroFactory.Create(character, skinIndex);
                hero.transform.SetParent(stage.transform, false);
                SetLayerRecursive(hero.transform, PortraitLayer);
                foreach (ParticleSystem ps in hero.GetComponentsInChildren<ParticleSystem>(true))
                    ps.gameObject.SetActive(false);
                Transform shadow = hero.transform.Find("ContactShadow");
                if (shadow != null) shadow.gameObject.SetActive(false);
                // Le blush transparent (SoftDisc) rend noir sur fond alpha :
                // on le masque pour le portrait (les joues restent rosées
                // par la lumière chaude).
                foreach (Transform t in hero.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Cheek") t.gameObject.SetActive(false);

                HeroAnimator animator = hero.GetComponent<HeroAnimator>();
                if (animator != null)
                {
                    animator.PlayPresent();
                    animator.SetExpression(expression);
                    // Pose figée à un instant lisible de la présentation.
                    for (int i = 0; i < 42; i++) animator.Simulate(1f / 60f);
                    // Kai balaie l'horizon du regard en présentation :
                    // on le recadre face caméra pour le portrait.
                    if (character == CharacterId.Kai)
                        hero.transform.localRotation = Quaternion.Euler(0f, -26f, 0f);
                }

                AddLight(stage.transform, new Vector3(2.2f, 3.2f, 3.4f),
                    new Color(1f, 0.94f, 0.86f), 2.6f);
                AddLight(stage.transform, new Vector3(-3f, 1.6f, 2.2f),
                    new Color(0.65f, 0.8f, 1f), 1.1f);
                AddLight(stage.transform, new Vector3(0f, 2.4f, -3f),
                    new Color(0.4f, 0.9f, 1f), 1.4f);

                GameObject camObject = new GameObject("HeroPortraitCamera");
                camObject.hideFlags = HideFlags.HideAndDontSave;
                camObject.transform.SetParent(stage.transform, false);
                // Tête + épaules, léger trois-quarts : accessoires signatures
                // visibles (écharpe, barbe, couettes, jumelles, lunettes).
                camObject.transform.localPosition = new Vector3(0.36f, 1.60f, 2.35f);
                Camera camera = camObject.AddComponent<Camera>();
                camera.cullingMask = 1 << PortraitLayer;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
                camera.fieldOfView = 30f;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 10f;
                camera.transform.LookAt(stage.transform.position +
                    new Vector3(0f, 1.44f, 0f));

                RenderTexture rt = new RenderTexture(size, size, 24,
                    RenderTextureFormat.ARGB32)
                {
                    antiAliasing = 4
                };
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = rt;
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0f, 0f, size, size), 0, 0);
                texture.Apply();
                RenderTexture.active = previous;
                camera.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                texture.name = "Portrait_" + character + "_" + skinIndex;
                return texture;
            }
            finally
            {
                Object.DestroyImmediate(stage);
            }
        }

        private static void AddLight(Transform parent, Vector3 localPosition,
            Color color, float intensity)
        {
            GameObject go = new GameObject("PortraitLight");
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.cullingMask = 1 << PortraitLayer;
            go.transform.LookAt(parent.position + new Vector3(0f, 1.3f, 0f));
        }

        private static void SetLayerRecursive(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root)
                SetLayerRecursive(child, layer);
        }
    }
}
