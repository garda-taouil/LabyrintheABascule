using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Labyrinthe.EditorTools
{
    /// <summary>
    /// Crée ou charge toutes les ressources partagées : réglages d'import des textures,
    /// matériaux (URP Lit ou Standard), PhysicsMaterials, actions d'entrée, sons, sprites, police.
    /// </summary>
    internal sealed class AssetLibrary
    {
        // --- Physique ---
        public PhysicsMaterial BallPhysics;
        public PhysicsMaterial WoodPhysics;

        // --- Matériaux communs ---
        public Material BallMetal;
        public Material HolePit;
        public Material HoleRim;
        public Material CheckpointIdle;
        public Material CheckpointActive;
        public Material StartMarker;
        public Material GoalMarker;
        public Material Pillar;
        public Material Pedestal;
        public Material Confetti;


        // --- Sons ---
        public AudioClip SfxBeep, SfxGo, SfxCheckpoint, SfxFall, SfxGoal;

        // --- Interface ---
        public Sprite RoundedSprite;
        public Sprite SoftCircleSprite;
        public TMP_FontAsset Font;

        private readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static bool IsUrp
        {
            get
            {
                RenderPipelineAsset rp = GraphicsSettings.currentRenderPipeline;
                return rp != null && rp.GetType().FullName != null && rp.GetType().FullName.Contains("Universal");
            }
        }

        public static AssetLibrary Create()
        {
            var lib = new AssetLibrary();
            Paths.EnsureFolder(Paths.Materials);
            Paths.EnsureFolder(Paths.PhysicsMaterials);
            lib.ConfigureTextureImports();
            lib.CreatePhysicsMaterials();
            lib.CreateCommonMaterials();
            lib.LoadInput();
            lib.LoadAudio();
            lib.LoadUiResources();
            AssetDatabase.SaveAssets();
            return lib;
        }

        // ------------------------------------------------------------------ Textures

        private void ConfigureTextureImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Paths.Textures }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (path.Contains("_Normal"))
                {
                    if (importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        changed = true;
                    }
                }
                else if (path.Contains("/UI_"))
                {
                    if (importer.textureType != TextureImporterType.Sprite)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                        importer.spriteImportMode = SpriteImportMode.Single;
                        importer.mipmapEnabled = false;
                        importer.alphaIsTransparency = true;
                        importer.wrapMode = TextureWrapMode.Clamp;
                        changed = true;
                    }
                    if (path.Contains("RoundedRect") && importer.spriteBorder != new Vector4(40, 40, 40, 40))
                    {
                        importer.spriteBorder = new Vector4(40, 40, 40, 40); // 9-slice : coins arrondis non déformés
                        changed = true;
                    }
                }
                else if (importer.wrapMode != TextureWrapMode.Repeat || importer.anisoLevel < 4)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.anisoLevel = 8; // texture nette même vue de biais
                    changed = true;
                }

                if (changed) importer.SaveAndReimport();
            }
        }

        public static Texture2D LoadTexture(string fileName)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Paths.Textures}/{fileName}.png");
            if (tex == null) Debug.LogError($"[Labyrinthe] Texture introuvable : {Paths.Textures}/{fileName}.png");
            return tex;
        }

        // ------------------------------------------------------------------ Physique

        private void CreatePhysicsMaterials()
        {
            // Bille : rebond raisonnable, peu de frottement (elle doit quand même rouler, pas glisser).
            BallPhysics = CreateOrUpdatePhysics("BallPhysics", 0.35f, 0.18f, 0.22f);
            // Bois du plateau et des murs.
            WoodPhysics = CreateOrUpdatePhysics("WoodPhysics", 0.25f, 0.30f, 0.35f);
        }

        private static PhysicsMaterial CreateOrUpdatePhysics(string name, float bounciness, float dynamicFriction, float staticFriction)
        {
            string path = $"{Paths.PhysicsMaterials}/{name}.asset";
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (mat == null)
            {
                mat = new PhysicsMaterial(name);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.bounciness = bounciness;
            mat.dynamicFriction = dynamicFriction;
            mat.staticFriction = staticFriction;
            mat.frictionCombine = PhysicsMaterialCombine.Average;
            mat.bounceCombine = PhysicsMaterialCombine.Average;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ------------------------------------------------------------------ Matériaux

        private static Shader LitShader()
        {
            Shader s = IsUrp ? Shader.Find("Universal Render Pipeline/Lit") : null;
            if (s == null) s = Shader.Find("Standard");
            if (s == null) s = Shader.Find("Universal Render Pipeline/Lit");
            return s;
        }

        private static Shader ParticleShader()
        {
            Shader s = IsUrp ? Shader.Find("Universal Render Pipeline/Particles/Unlit") : Shader.Find("Particles/Standard Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");
            return s;
        }

        /// <summary>Crée (ou remplace) un matériau « Lit » et l'enregistre comme asset.</summary>
        public Material Lit(string name, Color color, float metallic, float smoothness,
            Texture2D albedo = null, Texture2D normal = null, Vector2? tiling = null, Color? emission = null, float normalStrength = 0.5f)
        {
            if (cache.TryGetValue(name, out Material cached)) return cached;

            string path = $"{Paths.Materials}/{name}.mat";
            AssetDatabase.DeleteAsset(path);
            var m = new Material(LitShader()) { name = name };

            SetColor(m, "_BaseColor", color);
            SetColor(m, "_Color", color);
            if (albedo != null)
            {
                SetTexture(m, "_BaseMap", albedo, tiling);
                SetTexture(m, "_MainTex", albedo, tiling);
            }
            if (normal != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normal);
                if (tiling.HasValue) m.SetTextureScale("_BumpMap", tiling.Value);
                SetFloat(m, "_BumpScale", normalStrength);
                m.EnableKeyword("_NORMALMAP");
            }
            SetFloat(m, "_Metallic", metallic);
            SetFloat(m, "_Smoothness", smoothness);  // URP
            SetFloat(m, "_Glossiness", smoothness);  // Standard
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                SetColor(m, "_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            AssetDatabase.CreateAsset(m, path);
            cache[name] = m;
            return m;
        }

        private static void SetColor(Material m, string prop, Color c) { if (m.HasProperty(prop)) m.SetColor(prop, c); }
        private static void SetFloat(Material m, string prop, float v) { if (m.HasProperty(prop)) m.SetFloat(prop, v); }
        private static void SetTexture(Material m, string prop, Texture tex, Vector2? tiling)
        {
            if (!m.HasProperty(prop)) return;
            m.SetTexture(prop, tex);
            if (tiling.HasValue) m.SetTextureScale(prop, tiling.Value);
        }

        /// <summary>Bois du plateau, des murs ou du cadre (les UV des maillages sont en mètres / 4).</summary>
        public Material Wood(string wood, string role)
        {
            float smoothness = role == "Board" ? 0.42f : role == "Wall" ? 0.38f : 0.5f;
            return Lit($"Wood_{wood}_{role}", Color.white, 0f, smoothness,
                LoadTexture($"Wood_{wood}_Albedo"), LoadTexture($"Wood_{wood}_Normal"), Vector2.one, null, 0.35f);
        }

        public Material Felt(string felt)
        {
            return Lit($"Felt_{felt}", Color.white, 0f, 0.05f, LoadTexture($"Felt_{felt}_Albedo"), null, new Vector2(10f, 10f));
        }

        private void CreateCommonMaterials()
        {
            BallMetal = Lit("Ball_Chrome", new Color(0.86f, 0.87f, 0.90f), 1f, 0.93f);
            HolePit = Lit("Hole_Pit", new Color(0.015f, 0.012f, 0.01f), 0f, 0.05f);
            HoleRim = Lit("Hole_Rim", new Color(0.18f, 0.16f, 0.14f), 0.8f, 0.55f);
            CheckpointIdle = Lit("Checkpoint_Idle", new Color(0.20f, 0.55f, 0.75f), 0f, 0.5f, emission: new Color(0.05f, 0.22f, 0.35f));
            CheckpointActive = Lit("Checkpoint_Active", new Color(0.30f, 0.95f, 0.50f), 0f, 0.6f, emission: new Color(0.25f, 1.4f, 0.45f));
            StartMarker = Lit("Start_Marker", new Color(0.92f, 0.92f, 0.90f), 0f, 0.4f, emission: new Color(0.18f, 0.18f, 0.18f));
            GoalMarker = Lit("Goal_Gold", new Color(1f, 0.78f, 0.25f), 0.6f, 0.7f, emission: new Color(1.6f, 1.0f, 0.25f));
            Pillar = Lit("Pillar_Brass", new Color(0.78f, 0.62f, 0.32f), 1f, 0.75f);
            Pedestal = Lit("Pedestal_Metal", new Color(0.12f, 0.12f, 0.13f), 0.9f, 0.6f);

            string confettiPath = $"{Paths.Materials}/Confetti.mat";
            AssetDatabase.DeleteAsset(confettiPath);
            Confetti = new Material(ParticleShader()) { name = "Confetti" };
            AssetDatabase.CreateAsset(Confetti, confettiPath);
        }

        // ------------------------------------------------------------------ Entrées, sons, interface

        private void LoadInput()
        {
            // S'assure que le fichier .inputactions est importé (ses sous-assets doivent exister sur le disque).
            AssetDatabase.ImportAsset(Paths.InputActions, ImportAssetOptions.ForceSynchronousImport);
        }

        // Les références sont relues à chaque utilisation : un objet chargé plus tôt peut devenir
        // invalide si Unity réimporte le fichier pendant la construction.
        public InputActionReference Tilt => FindActionReference("Tilt");
        public InputActionReference Pause => FindActionReference("Pause");
        public InputActionReference Restart => FindActionReference("Restart");

        /// <summary>
        /// L'importeur de l'Input System crée un sous-asset InputActionReference par action
        /// (ce sont les objets qu'on glisse dans l'Inspector).
        /// </summary>
        private static InputActionReference FindActionReference(string actionName)
        {
            InputActionReference fallback = null;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(Paths.InputActions))
            {
                if (!(o is InputActionReference r) || r.action == null || r.action.name != actionName)
                    continue;
                if (!EditorUtility.IsPersistent(r))
                    continue;
                if ((r.hideFlags & HideFlags.HideInHierarchy) == 0)
                    return r;
                fallback = r; // ancienne référence cachée (compatibilité) : utilisable aussi
            }
            if (fallback != null) return fallback;
            Debug.LogError($"[Labyrinthe] Action « {actionName} » introuvable dans {Paths.InputActions}.");
            return null;
        }

        private void LoadAudio()
        {
            SfxBeep = LoadClip("Sfx_Beep");
            SfxGo = LoadClip("Sfx_Go");
            SfxCheckpoint = LoadClip("Sfx_Checkpoint");
            SfxFall = LoadClip("Sfx_Fall");
            SfxGoal = LoadClip("Sfx_Goal");
        }

        private static AudioClip LoadClip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Paths.Audio}/{name}.wav");
            if (clip == null) Debug.LogWarning($"[Labyrinthe] Son introuvable : {name}.wav");
            return clip;
        }

        private void LoadUiResources()
        {
            RoundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Paths.Textures}/UI_RoundedRect.png");
            SoftCircleSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Paths.Textures}/UI_SoftCircle.png");
            if (RoundedSprite == null) Debug.LogError("[Labyrinthe] Sprite UI_RoundedRect introuvable.");
            Font = TMP_Settings.defaultFontAsset;
            if (Font == null) Debug.LogError("[Labyrinthe] Aucune police TextMeshPro par défaut : importez « TMP Essential Resources ».");
        }
    }
}
