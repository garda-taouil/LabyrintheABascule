using System.Collections.Generic;
using Labyrinthe.Gameplay;
using Labyrinthe.Managers;
using Labyrinthe.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Labyrinthe.EditorTools
{
    /// <summary>Ressources partagées pendant la construction.</summary>
    internal sealed class BuildContext
    {
        public AssetLibrary Lib;
        public GameObject GameManagerPrefab;
        public GameObject BallPrefab;
        public Object PostProfile;
    }

    /// <summary>Construit les prefabs et les cinq scènes du jeu.</summary>
    internal static class SceneFactory
    {
        private const float CameraPitch = 55f;
        private const float CameraFov = 40f;

        // ================================================================== Prefabs

        /// <summary>
        /// Prefab GameManager : GameManager + Canvas « Fader » (fondu au noir).
        /// Il est posé dans CHAQUE scène ; le singleton détruit les exemplaires en trop.
        /// </summary>
        public static GameObject CreateGameManagerPrefab()
        {
            Paths.EnsureFolder(Paths.Prefabs);
            var root = new GameObject("GameManager");
            var gm = root.AddComponent<GameManager>();
            root.AddComponent<FrameRateTester>(); // F1 = 30 i/s, F2 = 144 i/s, F3 = sans limite

            Canvas canvas = UIKit.MakeCanvas("Fader", 1000);
            canvas.transform.SetParent(root.transform, false);
            var group = canvas.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;            // transparent dans l'éditeur ; ScreenFader le passe au noir au lancement
            group.blocksRaycasts = false;
            Image black = UIKit.Panel("Black", canvas.transform, Color.black, false);
            UIKit.Stretch(black.rectTransform);
            black.raycastTarget = true;
            var fader = canvas.gameObject.AddComponent<ScreenFader>();

            Inspect.Ref(gm, "fader", fader);
            Inspect.Int(gm, "mainMenuBuildIndex", 0);
            Inspect.Int(gm, "firstLevelBuildIndex", 1);
            Inspect.Int(gm, "levelCount", 3);
            Inspect.Int(gm, "endScreenBuildIndex", 4);
            Inspect.Float(gm, "fadeDuration", 0.4f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Paths.Prefabs}/GameManager.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Prefab Ball : sphère métallique, Rigidbody (Continuous Dynamic), BallController, BallRespawn.</summary>
        public static GameObject CreateBallPrefab(AssetLibrary lib)
        {
            Paths.EnsureFolder(Paths.Prefabs);
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Ball";
            ball.transform.localScale = Vector3.one * 0.6f; // rayon 0,3 m
            ball.GetComponent<MeshRenderer>().sharedMaterial = lib.BallMetal;
            var sphere = ball.GetComponent<SphereCollider>();
            sphere.sharedMaterial = lib.BallPhysics;

            var body = ball.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.linearDamping = 0.05f;
            body.angularDamping = 0.3f;
            body.useGravity = true;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var controller = ball.AddComponent<BallController>();
            Inspect.Float(controller, "maxSpeed", 12f);
            Inspect.Float(controller, "maxAngularSpeed", 60f);
            Inspect.Float(controller, "maxDepenetrationSpeed", 3f);
            var respawn = ball.AddComponent<BallRespawn>();
            Inspect.Float(respawn, "spawnHeight", 0.4f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(ball, $"{Paths.Prefabs}/Ball.prefab");
            Object.DestroyImmediate(ball);
            return prefab;
        }

        // ================================================================== Niveaux

        public static string BuildLevel(LevelDefinition def, BuildContext ctx)
        {
            AssetLibrary lib = ctx.Lib;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MazeData maze = def.Parse();

            // --- Plateau ---
            BoardBuildResult board = BoardBuilder.Build(def, maze, lib, true);

            // --- Décor, lumière, caméra ---
            Camera cam = BuildEnvironment(def.Theme, board, Vector3.zero, lib, 1.18f);
            cam.gameObject.AddComponent<CameraIntro>();
            PostProcessSetup.AddToScene(ctx.PostProfile, cam);

            // --- Bille ---
            var ballObject = (GameObject)PrefabUtility.InstantiatePrefab(ctx.BallPrefab);
            ballObject.name = "Ball";
            ballObject.transform.position = board.StartPoint.position + Vector3.up * 0.31f; // posée sur le plateau (rayon 0,3 m)
            var respawn = ballObject.GetComponent<BallRespawn>();
            var points = new List<Object> { board.StartPoint };
            points.AddRange(board.CheckpointPoints);
            Inspect.Refs(respawn, "checkpoints", points.ToArray());
            Inspect.Ref(respawn, "board", board.Tilt);

            // --- Zone de chute de secours (bille sortie du plateau) ---
            float tableY = TableHeight(board);
            var fallZone = new GameObject("FallZone");
            fallZone.transform.position = new Vector3(0f, tableY - 3f, 0f);
            var fallCollider = fallZone.AddComponent<BoxCollider>();
            fallCollider.isTrigger = true;
            fallCollider.size = new Vector3(120f, 2f, 120f);
            fallZone.AddComponent<HoleTrigger>();

            // --- Gestion du niveau ---
            var timerObject = new GameObject("GameTimer");
            var timer = timerObject.AddComponent<GameTimer>();

            var levelObject = new GameObject("LevelManager");
            var level = levelObject.AddComponent<LevelManager>();
            Inspect.Int(level, "levelNumber", def.Number);
            Inspect.Str(level, "levelTitle", def.Title);
            Inspect.Ref(level, "board", board.Tilt);
            Inspect.Ref(level, "ball", ballObject.GetComponent<BallController>());
            Inspect.Ref(level, "respawn", respawn);
            Inspect.Ref(level, "timer", timer);
            Inspect.Ref(level, "goal", board.Goal);
            Inspect.Ref(level, "restartAction", lib.Restart);
            Inspect.Float(level, "countdownSeconds", 3f);

            // --- Sons ---
            var audioObject = new GameObject("Audio");
            var source = audioObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            var sfx = audioObject.AddComponent<SfxPlayer>();
            Inspect.Ref(sfx, "level", level);
            Inspect.Ref(sfx, "respawn", respawn);
            Inspect.Ref(sfx, "goal", board.Goal);
            Inspect.Ref(sfx, "countdownBeep", lib.SfxBeep);
            Inspect.Ref(sfx, "goBeep", lib.SfxGo);
            Inspect.Ref(sfx, "checkpoint", lib.SfxCheckpoint);
            Inspect.Ref(sfx, "fall", lib.SfxFall);
            Inspect.Ref(sfx, "victory", lib.SfxGoal);

            // --- GameManager (prefab), EventSystem, interface ---
            AddGameManager(ctx);
            UIKit.MakeEventSystem();
            UIScreens.BuildLevelUI(level, lib);

            string path = Paths.Scene(def.SceneName);
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        // ================================================================== Menus

        public static string BuildMainMenu(BuildContext ctx)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LevelDefinition def = MazeLayouts.Level1;
            BoardBuildResult board = BoardBuilder.Build(def, def.Parse(), ctx.Lib, false);
            board.Board.AddComponent<MenuBackdrop>();
            // Le plateau est décalé vers la droite pour laisser la place au menu.
            Camera cam = BuildEnvironment(def.Theme, board, new Vector3(-board.HalfExtents.x * 0.95f, 0f, -0.5f), ctx.Lib, 1.05f);
            PostProcessSetup.AddToScene(ctx.PostProfile, cam);
            AddGameManager(ctx);
            UIKit.MakeEventSystem();
            UIScreens.BuildMainMenuUI(ctx.Lib);
            string path = Paths.Scene("MainMenu");
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        public static string BuildEndScreen(BuildContext ctx)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LevelDefinition def = MazeLayouts.Level3;
            BoardBuildResult board = BoardBuilder.Build(def, def.Parse(), ctx.Lib, false);
            board.Board.AddComponent<MenuBackdrop>();
            Camera cam = BuildEnvironment(def.Theme, board, Vector3.zero, ctx.Lib, 1.0f);
            PostProcessSetup.AddToScene(ctx.PostProfile, cam);
            AddGameManager(ctx);
            UIKit.MakeEventSystem();
            UIScreens.BuildEndScreenUI(ctx.Lib);
            string path = Paths.Scene("EndScreen");
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        // ================================================================== Environnement

        private static void AddGameManager(BuildContext ctx)
        {
            var gm = (GameObject)PrefabUtility.InstantiatePrefab(ctx.GameManagerPrefab);
            gm.name = "GameManager";
            gm.transform.SetAsFirstSibling();
        }

        private static float TableHeight(BoardBuildResult board)
        {
            // Assez bas pour que le plateau incliné à 15° ne touche jamais la table.
            return -(board.HalfDiagonal * Mathf.Sin(15f * Mathf.Deg2Rad)) - 1.2f;
        }

        /// <summary>Ambiance, lumière, table, pied, sonde de réflexion et caméra. Renvoie la caméra.</summary>
        private static Camera BuildEnvironment(LevelTheme theme, BoardBuildResult board, Vector3 cameraTarget, AssetLibrary lib, float margin)
        {
            // --- Lumière ambiante (dégradé ciel / horizon / sol : aucun « baking » nécessaire) ---
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = theme.AmbientSky;
            RenderSettings.ambientEquatorColor = theme.AmbientEquator;
            RenderSettings.ambientGroundColor = theme.AmbientGround;
            RenderSettings.fog = false;

            // --- Soleil ---
            var sunObject = new GameObject("Directional Light");
            sunObject.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = theme.LightColor;
            sun.intensity = AssetLibrary.IsUrp ? theme.LightIntensity : theme.LightIntensity * 0.75f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            RenderSettings.sun = sun;

            // --- Table en feutre et pied du plateau ---
            var environment = new GameObject("Environment");
            float tableY = TableHeight(board);
            GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "Table";
            table.transform.SetParent(environment.transform, false);
            table.transform.localScale = new Vector3(90f, 0.4f, 90f);
            table.transform.position = new Vector3(0f, tableY - 0.2f, 0f);
            table.GetComponent<MeshRenderer>().sharedMaterial = lib.Felt(theme.Felt);
            Object.DestroyImmediate(table.GetComponent<Collider>());

            GameObject pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            pedestal.transform.SetParent(environment.transform, false);
            float pedestalTop = -1.2f;
            float height = pedestalTop - tableY;
            pedestal.transform.position = new Vector3(0f, (pedestalTop + tableY) * 0.5f, 0f);
            pedestal.transform.localScale = new Vector3(1.4f, height * 0.5f, 1.4f);
            pedestal.GetComponent<MeshRenderer>().sharedMaterial = lib.Pedestal;
            Object.DestroyImmediate(pedestal.GetComponent<Collider>());

            // --- Sonde de réflexion temps réel : la bille chromée reflète le plateau ---
            var probeObject = new GameObject("Reflection Probe");
            probeObject.transform.SetParent(environment.transform, false);
            probeObject.transform.position = new Vector3(0f, 2f, 0f);
            var probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(board.HalfExtents.x * 2f + 8f, 12f, board.HalfExtents.y * 2f + 8f);
            probe.resolution = 256;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = theme.Background;

            // --- Caméra : vue de dessus légèrement inclinée, cadrée sur tout le plateau ---
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            var cam = cameraObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = theme.Background;
            cam.fieldOfView = CameraFov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 250f;
            cam.allowHDR = true;
            cameraObject.AddComponent<AudioListener>();

            float tanHalf = Mathf.Tan(CameraFov * 0.5f * Mathf.Deg2Rad);
            float sinP = Mathf.Sin(CameraPitch * Mathf.Deg2Rad);
            float cosP = Mathf.Cos(CameraPitch * Mathf.Deg2Rad);
            float halfX = board.HalfExtents.x, halfZ = board.HalfExtents.y;
            float distVertical = (halfZ * sinP + 1f) / tanHalf;
            float distHorizontal = halfX / (tanHalf * 16f / 9f);
            float distance = Mathf.Max(distVertical, distHorizontal) * margin + halfZ * cosP * 0.5f;
            cameraObject.transform.rotation = Quaternion.Euler(CameraPitch, 0f, 0f);
            cameraObject.transform.position = cameraTarget + cameraObject.transform.rotation * new Vector3(0f, 0f, -distance);
            return cam;
        }
    }
}
