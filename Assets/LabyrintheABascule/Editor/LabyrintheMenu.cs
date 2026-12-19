using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Labyrinthe.EditorTools
{
    /// <summary>
    /// Menu « Labyrinthe » de l'éditeur Unity.
    /// « Construire tout le projet » crée, en une fois : matériaux, PhysicsMaterials, maillages,
    /// prefabs, les 5 scènes (MainMenu, Level1, Level2, Level3, EndScreen) et la liste des Build Profiles.
    /// Relancer la commande reconstruit tout proprement (les scènes générées sont remplacées).
    /// </summary>
    public static class LabyrintheMenu
    {
        [MenuItem("Labyrinthe/1. Construire tout le projet", priority = 1)]
        public static void BuildEverything()
        {
            if (!EnsureTextMeshProResources())
                return;

            if (AssetDatabase.IsValidFolder(Paths.Scenes) &&
                !EditorUtility.DisplayDialog("Labyrinthe à bascule",
                    "Les scènes générées (MainMenu, Level1, Level2, Level3, EndScreen) vont être reconstruites.\n" +
                    "Les modifications faites à la main dans ces scènes seront perdues.\n\nContinuer ?",
                    "Reconstruire", "Annuler"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            string error = ValidateLayouts();
            if (error != null)
            {
                EditorUtility.DisplayDialog("Labyrinthe à bascule", "Un labyrinthe est invalide :\n" + error, "OK");
                return;
            }

            try
            {
                Progress("Préparation des dossiers", 0.02f);
                AssetDatabase.DeleteAsset(Paths.Generated);
                AssetDatabase.DeleteAsset(Paths.Scenes);
                Paths.EnsureFolder(Paths.Generated);
                Paths.EnsureFolder(Paths.Scenes);

                Progress("Matériaux, physique, entrées", 0.08f);
                var ctx = new BuildContext { Lib = AssetLibrary.Create() };
                if (ctx.Lib.Tilt == null || ctx.Lib.Pause == null || ctx.Lib.Restart == null)
                    throw new InvalidOperationException("Actions d'entrée introuvables : vérifiez que le paquet Input System est installé et que LabyrintheControls.inputactions est importé.");
                UIKit.Init(ctx.Lib);
                QualitySettings.realtimeReflectionProbes = true; // la sonde temps réel fait briller la bille chromée
                ctx.PostProfile = PostProcessSetup.CreateProfile();

                Progress("Prefabs", 0.15f);
                ctx.GameManagerPrefab = SceneFactory.CreateGameManagerPrefab();
                ctx.BallPrefab = SceneFactory.CreateBallPrefab(ctx.Lib);

                var scenes = new List<string>();
                Progress("Scène MainMenu", 0.25f);
                scenes.Add(SceneFactory.BuildMainMenu(ctx));

                LevelDefinition[] levels = MazeLayouts.All;
                for (int i = 0; i < levels.Length; i++)
                {
                    Progress($"Scène {levels[i].SceneName}", 0.35f + 0.15f * i);
                    scenes.Add(SceneFactory.BuildLevel(levels[i], ctx));
                }

                Progress("Scène EndScreen", 0.85f);
                scenes.Add(SceneFactory.BuildEndScreen(ctx));

                Progress("Build Profiles", 0.95f);
                RegisterScenes(scenes);
                AssetDatabase.SaveAssets();

                EditorSceneManager.OpenScene(scenes[0]);
                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog("Labyrinthe à bascule",
                    "Projet construit !\n\n" +
                    "• 5 scènes dans Assets/LabyrintheABascule/Scenes\n" +
                    "• Liste des scènes : MainMenu, Level1, Level2, Level3, EndScreen\n\n" +
                    "La scène MainMenu est ouverte : appuyez sur Play.", "Jouer !");
            }
            catch (Exception e)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Labyrinthe à bascule", "La construction a échoué :\n" + e.Message + "\n\nDétails dans la Console.", "OK");
            }
        }

        [MenuItem("Labyrinthe/2. Ouvrir le menu principal", priority = 20)]
        public static void OpenMainMenu() => OpenScene("MainMenu");

        [MenuItem("Labyrinthe/3. Vérifier les labyrinthes", priority = 21)]
        public static void CheckLayouts()
        {
            var report = new StringBuilder();
            foreach (LevelDefinition def in MazeLayouts.All)
            {
                MazeData maze = def.Parse();
                report.AppendLine($"{def.SceneName} « {def.Title} » : {maze.Width}×{maze.Height} cases, {maze.Holes.Count} trous, " +
                                  $"{maze.Checkpoints.Count} checkpoints, {maze.Pillars.Count} piliers, parcours = {maze.SolutionLength()} cases");
            }
            string error = ValidateLayouts();
            report.AppendLine(error == null ? "\nTous les labyrinthes sont jouables." : "\nERREUR : " + error);
            Debug.Log(report.ToString());
            EditorUtility.DisplayDialog("Labyrinthe à bascule", report.ToString(), "OK");
        }

        [MenuItem("Labyrinthe/4. Effacer les meilleurs temps (PlayerPrefs)", priority = 40)]
        public static void ClearBestTimes()
        {
            if (!EditorUtility.DisplayDialog("Labyrinthe à bascule", "Effacer les meilleurs temps des 3 niveaux ?", "Effacer", "Annuler"))
                return;
            new Core.BestTimeBook(new Core.PlayerPrefsBestTimeStorage()).ClearAll(3);
            Debug.Log("[Labyrinthe] Meilleurs temps effacés.");
        }

        // ------------------------------------------------------------------ Outils

        private static void OpenScene(string name)
        {
            string path = Paths.Scene(name);
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            {
                EditorUtility.DisplayDialog("Labyrinthe à bascule", "Scène introuvable. Lancez d'abord « Labyrinthe > 1. Construire tout le projet ».", "OK");
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(path);
        }

        /// <summary>Ordre de la liste des scènes (Build Profiles) : il définit l'ordre des niveaux.</summary>
        private static void RegisterScenes(List<string> scenePaths)
        {
            var list = new EditorBuildSettingsScene[scenePaths.Count];
            for (int i = 0; i < scenePaths.Count; i++)
                list[i] = new EditorBuildSettingsScene(scenePaths[i], true);
            EditorBuildSettings.scenes = list;
        }

        /// <summary>Renvoie null si les trois labyrinthes sont jouables, sinon un message d'erreur.</summary>
        public static string ValidateLayouts()
        {
            foreach (LevelDefinition def in MazeLayouts.All)
            {
                try
                {
                    MazeData maze = def.Parse();
                    if (maze.SolutionLength() < 0)
                        return $"{def.SceneName} : aucun chemin Départ → checkpoints → Arrivée sans trou.";
                }
                catch (FormatException e)
                {
                    return $"{def.SceneName} : {e.Message}";
                }
            }
            return null;
        }

        /// <summary>
        /// TextMeshPro a besoin de ses « Essential Resources » (police par défaut, réglages).
        /// Si elles manquent, on lance leur import et on demande de relancer la construction.
        /// </summary>
        private static bool EnsureTextMeshProResources()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null)
                return true;

            Type importer = TypeFinder.Find("TMPro.TMP_PackageResourceImporter", TypeFinder.TextMeshPro);
            MethodInfo import = importer?.GetMethod("ImportResources", BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(bool), typeof(bool), typeof(bool) }, null);
            if (import != null)
                import.Invoke(null, new object[] { true, false, false });
            else
                EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources");

            EditorUtility.DisplayDialog("Labyrinthe à bascule",
                "Les ressources de TextMeshPro (TMP Essential Resources) sont en cours d'import.\n\n" +
                "Quand l'import est terminé, relancez « Labyrinthe > 1. Construire tout le projet ».", "OK");
            return false;
        }

        private static void Progress(string step, float value)
        {
            EditorUtility.DisplayProgressBar("Labyrinthe à bascule", step, value);
        }
    }
}
