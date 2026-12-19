using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Labyrinthe.EditorTools
{
    /// <summary>Chemins du projet utilisés par l'outil de construction.</summary>
    internal static class Paths
    {
        public const string Root = "Assets/LabyrintheABascule";
        public const string Textures = Root + "/Textures";
        public const string Audio = Root + "/Audio";
        public const string InputActions = Root + "/Input/LabyrintheControls.inputactions";
        public const string Scenes = Root + "/Scenes";
        public const string Generated = Root + "/Generated";
        public const string Materials = Generated + "/Materials";
        public const string PhysicsMaterials = Generated + "/PhysicsMaterials";
        public const string Meshes = Generated + "/Meshes";
        public const string Prefabs = Generated + "/Prefabs";
        public const string Rendering = Generated + "/Rendering";

        public static string Scene(string sceneName) => $"{Scenes}/{sceneName}.unity";

        /// <summary>Crée un dossier (et ses parents) s'il n'existe pas.</summary>
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }

    /// <summary>
    /// Remplit les champs [SerializeField] d'un composant, exactement comme on le ferait
    /// à la main dans l'Inspector. Si un nom de champ est faux, la construction s'arrête
    /// avec un message clair (« échouer bruyamment »).
    /// </summary>
    internal static class Inspect
    {
        private static SerializedProperty Find(SerializedObject so, string field)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p == null)
                throw new InvalidOperationException($"Champ « {field} » introuvable sur {so.targetObject.GetType().Name} ({so.targetObject.name}).");
            return p;
        }

        public static void Ref(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Find(so, field);
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            // Vérification : la référence doit bien être enregistrée (sinon on s'arrête avec un message clair).
            if (value != null && new SerializedObject(target).FindProperty(field).objectReferenceValue == null)
                throw new InvalidOperationException($"La référence « {field} » de {target.GetType().Name} ({target.name}) n'a pas pu être enregistrée ({value.GetType().Name} « {value.name} »).");
        }

        public static void Refs(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Find(so, field);
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Float(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            Find(so, field).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Int(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            Find(so, field).intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Bool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            Find(so, field).boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Str(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            Find(so, field).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    internal static class TypeFinder
    {
        public const string CoreRP = "Unity.RenderPipelines.Core.Runtime";
        public const string Urp = "Unity.RenderPipelines.Universal.Runtime";
        public const string TextMeshPro = "Unity.TextMeshPro";

        /// <summary>
        /// Cherche un type par son nom complet dans un assembly donné (null s'il n'existe pas),
        /// par exemple quand le paquet URP n'est pas installé.
        /// </summary>
        public static Type Find(string fullName, string assemblyName)
        {
            return Type.GetType($"{fullName}, {assemblyName}", false);
        }
    }
}
