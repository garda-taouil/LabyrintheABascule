using System.Collections.Generic;
using Labyrinthe.Gameplay;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Labyrinthe.EditorTools
{
    /// <summary>Ce que produit la construction d'un plateau.</summary>
    internal sealed class BoardBuildResult
    {
        public GameObject Board;
        public BoardTilt Tilt;
        public Transform StartPoint;
        public readonly List<Transform> CheckpointPoints = new List<Transform>();
        public GoalTrigger Goal;
        public Vector2 HalfExtents;     // demi-largeur (x) et demi-profondeur (z), cadre compris
        public float HalfDiagonal;
    }

    /// <summary>
    /// Construit la hiérarchie d'un plateau à partir d'un MazeData :
    /// Board (Rigidbody cinématique + BoardTilt)
    ///  ├─ Floor (maillage percé + MeshCollider)
    ///  ├─ Frame (4 côtés du cadre)
    ///  ├─ Walls (murs fusionnés en segments droits)
    ///  ├─ Pillars, Holes (puits + HoleTrigger)
    ///  ├─ Checkpoints (Start, Checkpoint_1…)
    ///  └─ Goal (GoalTrigger)
    /// </summary>
    internal static class BoardBuilder
    {
        public const float CellSize = 1.5f;
        public const float WallThickness = 0.16f;
        public const float WallHeight = 0.55f;
        public const float FrameThickness = 0.7f;
        public const float FrameTop = 0.7f;
        public const float FrameBottom = -0.45f;
        public const float HoleRadius = 0.42f;
        public const float PitDepth = 1.1f;

        public static BoardBuildResult Build(LevelDefinition def, MazeData maze, AssetLibrary lib, bool gameplay)
        {
            var result = new BoardBuildResult();
            var meshes = new MeshStore($"{Paths.Meshes}/{def.SceneName}{(gameplay ? "" : "_Decor")}_Meshes.asset");
            LevelTheme theme = def.Theme;
            Material boardMat = lib.Wood(theme.BoardWood, "Board");
            Material wallMat = lib.Wood(theme.WallWood, "Wall");
            Material frameMat = lib.Wood(theme.FrameWood, "Frame");

            float halfW = maze.Width * CellSize * 0.5f;
            float halfH = maze.Height * CellSize * 0.5f;
            result.HalfExtents = new Vector2(halfW + FrameThickness, halfH + FrameThickness);
            result.HalfDiagonal = result.HalfExtents.magnitude;

            Vector3 CellCenter(Vector2Int cell) => new Vector3(
                (cell.x - (maze.Width - 1) * 0.5f) * CellSize, 0f, ((maze.Height - 1) * 0.5f - cell.y) * CellSize);

            // --- Racine : le plateau qui bascule ---
            var board = new GameObject("Board");
            result.Board = board;
            var body = board.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            if (gameplay)
            {
                result.Tilt = board.AddComponent<BoardTilt>();
                Inspect.Ref(result.Tilt, "tiltAction", lib.Tilt);
                Inspect.Float(result.Tilt, "maxTiltAngle", 15f);
                Inspect.Float(result.Tilt, "tiltSpeed", 45f);
                Inspect.Float(result.Tilt, "returnSpeed", 35f);
            }

            // --- Fond percé ---
            var floor = new GameObject("Floor");
            floor.transform.SetParent(board.transform, false);
            Mesh floorMesh = meshes.Get("Floor", () => MeshFactory.Floor(maze, CellSize, HoleRadius, CellCenter));
            floor.AddComponent<MeshFilter>().sharedMesh = floorMesh;
            var floorRenderer = floor.AddComponent<MeshRenderer>();
            floorRenderer.sharedMaterial = boardMat;
            floorRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            var floorCollider = floor.AddComponent<MeshCollider>();
            floorCollider.sharedMesh = floorMesh;
            floorCollider.sharedMaterial = lib.WoodPhysics;

            // --- Cadre ---
            var frame = Group("Frame", board.transform);
            float frameHeight = FrameTop - FrameBottom;
            float frameY = (FrameTop + FrameBottom) * 0.5f;
            float outerW = 2f * halfW + 2f * FrameThickness;
            AddBox("Frame_North", frame, new Vector3(0f, frameY, halfH + FrameThickness * 0.5f), new Vector3(outerW, frameHeight, FrameThickness), frameMat, lib, meshes);
            AddBox("Frame_South", frame, new Vector3(0f, frameY, -halfH - FrameThickness * 0.5f), new Vector3(outerW, frameHeight, FrameThickness), frameMat, lib, meshes);
            AddBox("Frame_East", frame, new Vector3(halfW + FrameThickness * 0.5f, frameY, 0f), new Vector3(FrameThickness, frameHeight, 2f * halfH), frameMat, lib, meshes);
            AddBox("Frame_West", frame, new Vector3(-halfW - FrameThickness * 0.5f, frameY, 0f), new Vector3(FrameThickness, frameHeight, 2f * halfH), frameMat, lib, meshes);

            // --- Murs intérieurs (segments alignés fusionnés) ---
            var walls = Group("Walls", board.transform);
            float wallY = (WallHeight - 0.02f) * 0.5f;
            int wallIndex = 0;
            for (int r = 1; r < maze.Height; r++)
            {
                int c = 0;
                while (c < maze.Width)
                {
                    if (!maze.HasTopWall(r, c)) { c++; continue; }
                    int c0 = c;
                    while (c < maze.Width && maze.HasTopWall(r, c)) c++;
                    int c1 = c - 1;
                    float x = (CellCenter(new Vector2Int(c0, r)).x + CellCenter(new Vector2Int(c1, r)).x) * 0.5f;
                    float z = CellCenter(new Vector2Int(c0, r)).z + CellSize * 0.5f;
                    float length = (c1 - c0 + 1) * CellSize + WallThickness;
                    AddBox($"Wall_{++wallIndex:00}", walls, new Vector3(x, wallY, z), new Vector3(length, WallHeight + 0.02f, WallThickness), wallMat, lib, meshes);
                }
            }
            for (int c = 1; c < maze.Width; c++)
            {
                int r = 0;
                while (r < maze.Height)
                {
                    if (!maze.HasLeftWall(r, c)) { r++; continue; }
                    int r0 = r;
                    while (r < maze.Height && maze.HasLeftWall(r, c)) r++;
                    int r1 = r - 1;
                    float z = (CellCenter(new Vector2Int(c, r0)).z + CellCenter(new Vector2Int(c, r1)).z) * 0.5f;
                    float x = CellCenter(new Vector2Int(c, r0)).x - CellSize * 0.5f;
                    float length = (r1 - r0 + 1) * CellSize + WallThickness;
                    AddBox($"Wall_{++wallIndex:00}", walls, new Vector3(x, wallY, z), new Vector3(WallThickness, WallHeight + 0.02f, length), wallMat, lib, meshes);
                }
            }

            // --- Piliers ---
            if (maze.Pillars.Count > 0)
            {
                var pillars = Group("Pillars", board.transform);
                int i = 0;
                foreach (Vector2Int cell in maze.Pillars)
                {
                    GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    p.name = $"Pillar_{++i:00}";
                    p.transform.SetParent(pillars, false);
                    p.transform.localPosition = CellCenter(cell) + Vector3.up * 0.32f;
                    p.transform.localScale = new Vector3(0.55f, 0.32f, 0.55f);
                    p.GetComponent<MeshRenderer>().sharedMaterial = lib.Pillar;
                    p.GetComponent<Collider>().sharedMaterial = lib.WoodPhysics;
                }
            }

            // --- Trous ---
            var holes = Group("Holes", board.transform);
            Mesh pitMesh = meshes.Get("Pit", () => MeshFactory.Pit(HoleRadius, PitDepth));
            Mesh rimMesh = meshes.Get("HoleRim", () => MeshFactory.Ring(HoleRadius, HoleRadius + 0.07f, "HoleRim"));
            int holeIndex = 0;
            foreach (Vector2Int cell in maze.Holes)
            {
                var hole = new GameObject($"Hole_{++holeIndex:00}");
                hole.transform.SetParent(holes, false);
                hole.transform.localPosition = CellCenter(cell);
                AddVisual("Pit", hole.transform, pitMesh, lib.HolePit, Vector3.zero, false);
                AddVisual("Rim", hole.transform, rimMesh, lib.HoleRim, Vector3.up * 0.004f, false);
                if (gameplay)
                {
                    // Zone de détection SOUS le trou : la bille y entre quand elle est tombée.
                    var trigger = hole.AddComponent<BoxCollider>();
                    trigger.isTrigger = true;
                    // Assez profond pour que la bille disparaisse dans le puits avant de réapparaître.
                    trigger.center = new Vector3(0f, -0.95f, 0f);
                    trigger.size = new Vector3(1.0f, 0.4f, 1.0f);
                    hole.AddComponent<HoleTrigger>();
                }
            }

            // --- Départ et checkpoints ---
            var points = Group("Checkpoints", board.transform);
            Mesh markerDisc = meshes.Get("MarkerDisc", () => MeshFactory.Disc(0.5f, "MarkerDisc"));
            Mesh markerRing = meshes.Get("MarkerRing", () => MeshFactory.Ring(0.5f, 0.6f, "MarkerRing"));

            var start = new GameObject("Start");
            start.transform.SetParent(points, false);
            start.transform.localPosition = CellCenter(maze.Start);
            AddVisual("Marker", start.transform, markerRing, lib.StartMarker, Vector3.up * 0.006f, false);
            bool lightWood = theme.BoardWood == "Maple" || theme.BoardWood == "Ash";
            var darkInk = new Color(0.12f, 0.08f, 0.05f, 0.9f);
            AddLabel(start.transform, "DÉPART", 2.4f, lightWood ? darkInk : new Color(1f, 1f, 1f, 0.92f), lib);
            result.StartPoint = start.transform;

            foreach (KeyValuePair<int, Vector2Int> cp in maze.Checkpoints)
            {
                var go = new GameObject($"Checkpoint_{cp.Key}");
                go.transform.SetParent(points, false);
                go.transform.localPosition = CellCenter(cp.Value);
                Renderer marker = AddVisual("Marker", go.transform, markerDisc, lib.CheckpointIdle, Vector3.up * 0.006f, false);
                marker.transform.localScale = new Vector3(0.95f, 1f, 0.95f);
                AddLabel(go.transform, cp.Key.ToString(), 5f, Color.white, lib);
                if (gameplay)
                {
                    var zone = go.AddComponent<BoxCollider>();
                    zone.isTrigger = true;
                    zone.center = new Vector3(0f, 0.4f, 0f);
                    zone.size = new Vector3(CellSize * 0.75f, 0.8f, CellSize * 0.75f);
                    var checkpoint = go.AddComponent<Checkpoint>();
                    Inspect.Int(checkpoint, "index", cp.Key);
                    Inspect.Ref(checkpoint, "indicator", marker);
                    Inspect.Ref(checkpoint, "activeMaterial", lib.CheckpointActive);
                }
                result.CheckpointPoints.Add(go.transform);
            }

            // --- Arrivée ---
            var goal = new GameObject("Goal");
            goal.transform.SetParent(board.transform, false);
            goal.transform.localPosition = CellCenter(maze.Goal);
            Renderer goalMarker = AddVisual("Marker", goal.transform, markerDisc, lib.GoalMarker, Vector3.up * 0.006f, false);
            goalMarker.transform.localScale = new Vector3(1.1f, 1f, 1.1f);
            AddLabel(goal.transform, "ARRIVÉE", 2.4f, darkInk, lib);

            var glow = new GameObject("Glow");
            glow.transform.SetParent(goal.transform, false);
            glow.transform.localPosition = Vector3.up * 0.9f;
            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.35f);
            light.range = 3f;
            light.intensity = 2.5f;
            light.shadows = LightShadows.None;

            if (gameplay)
            {
                var zone = goal.AddComponent<BoxCollider>();
                zone.isTrigger = true;
                zone.center = new Vector3(0f, 0.4f, 0f);
                zone.size = new Vector3(CellSize * 0.6f, 0.8f, CellSize * 0.6f);
                result.Goal = goal.AddComponent<GoalTrigger>();
                Inspect.Ref(result.Goal, "celebration", AddConfetti(goal.transform, lib));
            }

            return result;
        }

        // ------------------------------------------------------------------ Outils

        private static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void AddBox(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material, AssetLibrary lib, MeshStore meshes)
        {
            string key = $"Box_{size.x:0.###}x{size.y:0.###}x{size.z:0.###}";
            Mesh mesh = meshes.Get(key, () => MeshFactory.Box(size, key));
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
            col.sharedMaterial = lib.WoodPhysics;
        }

        private static Renderer AddVisual(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>Texte posé à plat sur le plateau (TextMeshPro 3D).</summary>
        private static void AddLabel(Transform parent, string text, float fontSize, Color color, AssetLibrary lib)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshPro>();
            if (lib.Font != null) tmp.font = lib.Font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.rectTransform.sizeDelta = new Vector2(1.4f, 1f);
            go.transform.localPosition = Vector3.up * 0.012f;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // couché, lisible depuis la caméra
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static ParticleSystem AddConfetti(Transform parent, AssetLibrary lib)
        {
            var go = new GameObject("Confetti");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 0.3f;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // le cône d'émission pointe vers le haut

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.2f), new Color(0.3f, 0.9f, 1f));
            main.gravityModifier = 0.9f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 150) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.2f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = lib.Confetti;
            return ps;
        }

        /// <summary>Marque les objets comme « Reflection Probe Static » (n'empêche pas le plateau de bouger).</summary>
        public static void MarkReflectionStatic(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.ReflectionProbeStatic);
        }
    }
}
