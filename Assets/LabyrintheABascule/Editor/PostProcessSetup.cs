using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Labyrinthe.EditorTools
{
    /// <summary>
    /// Post-traitement URP (bloom léger, tonemapping, vignette, contraste).
    /// Écrit par réflexion pour que le projet compile aussi sans URP (pipeline intégré) :
    /// si les types URP n'existent pas, cette étape est simplement ignorée.
    /// </summary>
    internal static class PostProcessSetup
    {
        private const string ProfilePath = Paths.Rendering + "/LabyrinthePostProcess.asset";

        private static Type T(string name) => TypeFinder.Find(name, name.Contains(".Universal.") ? TypeFinder.Urp : TypeFinder.CoreRP);

        public static Object CreateProfile()
        {
            if (!AssetLibrary.IsUrp) return null;
            Type profileType = T("UnityEngine.Rendering.VolumeProfile");
            if (profileType == null) return null;

            try
            {
                Paths.EnsureFolder(Paths.Rendering);
                AssetDatabase.DeleteAsset(ProfilePath);
                var profile = ScriptableObject.CreateInstance(profileType);
                profile.name = "LabyrinthePostProcess";
                AssetDatabase.CreateAsset(profile, ProfilePath);

                AddOverride(profile, "UnityEngine.Rendering.Universal.Bloom", c =>
                {
                    SetParam(c, "intensity", 0.55f);
                    SetParam(c, "threshold", 1.0f);
                    SetParam(c, "scatter", 0.65f);
                });
                AddOverride(profile, "UnityEngine.Rendering.Universal.Tonemapping", c => SetEnumParam(c, "mode", "ACES"));
                AddOverride(profile, "UnityEngine.Rendering.Universal.Vignette", c =>
                {
                    SetParam(c, "intensity", 0.28f);
                    SetParam(c, "smoothness", 0.45f);
                });
                AddOverride(profile, "UnityEngine.Rendering.Universal.ColorAdjustments", c =>
                {
                    SetParam(c, "postExposure", 0.15f);
                    SetParam(c, "contrast", 12f);
                    SetParam(c, "saturation", 8f);
                });

                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
                return profile;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Labyrinthe] Post-traitement ignoré : {e.Message}");
                return null;
            }
        }

        /// <summary>Ajoute un « Global Volume » à la scène courante et active le post-traitement de la caméra.</summary>
        public static void AddToScene(Object createdProfile, Camera camera)
        {
            if (createdProfile == null && !AssetLibrary.IsUrp) return;
            // On relit le profil depuis le disque : l'objet chargé plus tôt peut avoir été
            // déchargé par Unity lors de la création d'une nouvelle scène.
            Object profile = AssetDatabase.LoadMainAssetAtPath(ProfilePath);
            if (profile == null) return;
            try
            {
                Type volumeType = T("UnityEngine.Rendering.Volume");
                var go = new GameObject("Global Volume");
                Component volume = go.AddComponent(volumeType);
                volumeType.GetProperty("isGlobal")?.SetValue(volume, true);
                volumeType.GetField("sharedProfile")?.SetValue(volume, profile);

                Type cameraDataType = T("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
                if (cameraDataType != null && camera != null)
                {
                    Component data = camera.GetComponent(cameraDataType);
                    if (data == null) data = camera.gameObject.AddComponent(cameraDataType);
                    cameraDataType.GetProperty("renderPostProcessing")?.SetValue(data, true);
                    PropertyInfo aa = cameraDataType.GetProperty("antialiasing");
                    if (aa != null) aa.SetValue(data, Enum.Parse(aa.PropertyType, "SubpixelMorphologicalAntiAliasing"));
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Labyrinthe] Volume de post-traitement non ajouté : {e.Message}");
            }
        }

        private static void AddOverride(Object profile, string typeName, Action<object> configure)
        {
            Type type = T(typeName);
            if (type == null) return;
            MethodInfo add = profile.GetType().GetMethod("Add", new[] { typeof(Type), typeof(bool) });
            var component = (ScriptableObject)add.Invoke(profile, new object[] { type, true });
            component.name = type.Name;
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            configure(component);
            EditorUtility.SetDirty(component);
        }

        private static void SetParam(object component, string field, float value)
        {
            object param = component.GetType().GetField(field)?.GetValue(component);
            MethodInfo overrideMethod = param?.GetType().GetMethod("Override", new[] { typeof(float) });
            overrideMethod?.Invoke(param, new object[] { value });
        }

        private static void SetEnumParam(object component, string field, string enumValue)
        {
            object param = component.GetType().GetField(field)?.GetValue(component);
            if (param == null) return;
            foreach (MethodInfo m in param.GetType().GetMethods())
            {
                if (m.Name != "Override") continue;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length == 1 && ps[0].ParameterType.IsEnum)
                {
                    m.Invoke(param, new[] { Enum.Parse(ps[0].ParameterType, enumValue) });
                    return;
                }
            }
        }
    }
}
