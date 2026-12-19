using System.Collections;
using Labyrinthe.Core;
using Labyrinthe.Gameplay;
using Labyrinthe.Managers;
using Labyrinthe.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Labyrinthe.Tests
{
    /// <summary>
    /// Tests PlayMode : ils lancent réellement les scènes du jeu (la physique tourne).
    /// Prérequis : avoir lancé « Labyrinthe > 1. Construire tout le projet » (scènes dans Build Profiles).
    /// Fenêtre : Window > General > Test Runner > onglet PlayMode > Run All.
    /// </summary>
    public class GameplayPlayModeTests
    {
        private const float Timeout = 10f;

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        // ------------------------------------------------------------------ Outils

        private static IEnumerator LoadSceneDirect(string sceneName)
        {
            SceneManager.LoadScene(sceneName);
            float t = 0f;
            while (SceneManager.GetActiveScene().name != sceneName && t < Timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name, $"La scène {sceneName} ne s'est pas chargée (est-elle dans Build Profiles ?)");
            yield return null; // laisse passer Awake / Start
        }

        private static IEnumerator WaitForScene(string sceneName)
        {
            float t = 0f;
            while ((SceneManager.GetActiveScene().name != sceneName || GameManager.Instance == null || GameManager.Instance.IsLoading) && t < Timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name);
            yield return null; // les GameManager en double sont détruits à la fin de l'image
        }

        private static IEnumerator WaitUntilPlaying(LevelManager level)
        {
            float t = 0f;
            while (level.State != LevelState.Playing && t < Timeout)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.AreEqual(LevelState.Playing, level.State, "Le compte à rebours ne s'est pas terminé.");
        }

        private static IEnumerator StartLevel1()
        {
            yield return LoadSceneDirect("Level1");
            LevelManager level = Object.FindAnyObjectByType<LevelManager>();
            Assert.IsNotNull(level, "LevelManager introuvable dans Level1");
            yield return WaitUntilPlaying(level);
        }

        private static int CountLiveGameManagers()
        {
            int count = 0;
            foreach (GameManager gm in Resources.FindObjectsOfTypeAll<GameManager>())
            {
                // On ignore le prefab (asset) : seuls les objets présents dans une scène comptent.
                if (gm != null && gm.gameObject.scene.IsValid())
                    count++;
            }
            return count;
        }

        // ------------------------------------------------------------------ Test 1

        [UnityTest]
        public IEnumerator Test1_Board_NeverExceeds15Degrees()
        {
            yield return StartLevel1();
            LevelManager level = Object.FindAnyObjectByType<LevelManager>();
            BoardTilt board = level.Board;

            // Entrées excessives et combinées (comme clavier + manette en même temps).
            Vector2[] inputs = { new Vector2(5f, 5f), new Vector2(-3f, 2f), new Vector2(1f, -9f), new Vector2(-1f, -1f) };
            float maxSeen = 0f;
            foreach (Vector2 input in inputs)
            {
                board.SetSimulatedInput(input);
                for (int i = 0; i < 60; i++)
                {
                    yield return new WaitForFixedUpdate();
                    Vector3 e = board.transform.eulerAngles;
                    maxSeen = Mathf.Max(maxSeen, Mathf.Abs(TiltMath.ToSignedAngle(e.x)), Mathf.Abs(TiltMath.ToSignedAngle(e.z)));
                }
            }
            board.SetSimulatedInput(Vector2.zero);

            Assert.LessOrEqual(maxSeen, 15.01f, $"Inclinaison maximale observée : {maxSeen:0.00}°");
            Assert.Greater(maxSeen, 14.5f, "Le plateau devrait atteindre la limite avec une entrée maximale.");
        }

        // ------------------------------------------------------------------ Test 2

        [UnityTest]
        public IEnumerator Test2_Ball_DoesNotPassThroughWall_AtMaxSpeed()
        {
            Scene testScene = SceneManager.CreateScene("PhysicsTest");
            SceneManager.SetActiveScene(testScene);

            var material = new PhysicsMaterial("TestBall") { bounciness = 0.35f, dynamicFriction = 0.18f, staticFriction = 0.22f };

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.1f, 0f);
            floor.transform.localScale = new Vector3(20f, 0.2f, 20f);

            // Mur aussi fin que ceux du jeu (0,16 m).
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0f, 0.27f, 3f);
            wall.transform.localScale = new Vector3(8f, 0.55f, 0.16f);

            GameObject ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballObject.transform.localScale = Vector3.one * 0.6f;
            ballObject.transform.position = new Vector3(0f, 0.3f, 0f);
            ballObject.GetComponent<SphereCollider>().sharedMaterial = material;
            var body = ballObject.AddComponent<Rigidbody>();
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var ball = ballObject.AddComponent<BallController>();

            yield return new WaitForFixedUpdate();

            // Plusieurs tirs à la vitesse maximale, et un tir bien au-delà (bridé par maxLinearVelocity).
            float[] speeds = { ball.MaxSpeed, ball.MaxSpeed, 40f };
            foreach (float speed in speeds)
            {
                ball.TeleportTo(new Vector3(0f, 0.3f, 0f));
                body.linearVelocity = new Vector3(0f, 0f, speed);
                for (int i = 0; i < 50; i++)
                {
                    yield return new WaitForFixedUpdate();
                    Assert.Less(body.position.z, 3f, $"La bille a traversé le mur (vitesse {speed} m/s)");
                }
            }

            yield return SceneManager.UnloadSceneAsync(testScene);
        }

        // ------------------------------------------------------------------ Test 3

        [UnityTest]
        public IEnumerator Test3_Fall_RespawnsAtLastCheckpoint()
        {
            yield return StartLevel1();
            LevelManager level = Object.FindAnyObjectByType<LevelManager>();
            BallRespawn respawn = level.Respawn;
            BallController ball = level.Ball;

            Transform start = GameObject.Find("/Board/Checkpoints/Start").transform;
            Transform cp1 = GameObject.Find("Checkpoint_1").transform;
            Transform cp2 = GameObject.Find("Checkpoint_2").transform;
            Transform hole = GameObject.Find("Hole_01").transform;

            // On pose la bille sur le checkpoint 1 puis sur le 2 : les triggers doivent les enregistrer.
            ball.TeleportTo(cp1.position + Vector3.up * 0.4f);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(1, respawn.LastCheckpointIndex, "Checkpoint 1 non détecté");
            ball.TeleportTo(cp2.position + Vector3.up * 0.4f);
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(2, respawn.LastCheckpointIndex, "Checkpoint 2 non détecté");

            bool respawned = false;
            respawn.Respawned += _ => respawned = true;

            // La bille tombe dans un trou.
            ball.TeleportTo(hole.position + Vector3.up * 0.5f);
            float t = 0f;
            while (!respawned && t < 4f) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(respawned, "La chute dans le trou n'a pas été détectée");
            yield return new WaitForFixedUpdate();

            float toCp2 = Vector3.Distance(ball.transform.position, cp2.position);
            float toStart = Vector3.Distance(ball.transform.position, start.position);
            Assert.Less(toCp2, 1f, "La bille doit réapparaître sur le dernier checkpoint franchi (2)");
            Assert.Greater(toStart, toCp2, "La bille ne doit pas revenir au départ");
            Assert.AreEqual(1, level.Falls, "La chute doit être comptée");
        }

        // ------------------------------------------------------------------ Tests 4 et 5

        [UnityTest]
        public IEnumerator Test4_Levels_LoadInOrder_AndTest5_SingleGameManager()
        {
            yield return LoadSceneDirect("MainMenu");
            Assert.IsNotNull(GameManager.Instance, "GameManager absent du menu principal");
            GameManager first = GameManager.Instance;

            GameManager.Instance.LoadLevel(1);
            yield return WaitForScene("Level1");
            GameManager.Instance.LoadNextLevel();
            yield return WaitForScene("Level2");
            GameManager.Instance.LoadNextLevel();
            yield return WaitForScene("Level3");
            GameManager.Instance.LoadNextLevel();
            yield return WaitForScene("EndScreen"); // après le niveau 3 : écran de fin

            // Puis on recommence au niveau 1.
            GameManager.Instance.LoadLevel(1);
            yield return WaitForScene("Level1");
            yield return null;

            Assert.AreEqual(1, CountLiveGameManagers(), "Il ne doit exister qu'un seul GameManager");
            Assert.AreSame(first, GameManager.Instance, "C'est toujours le GameManager d'origine qui est conservé");
        }

        // ------------------------------------------------------------------ Tests 6 et 7

        [UnityTest]
        public IEnumerator Test6_Pause_FreezesBallAndTimer_AndTest7_ResumeContinues()
        {
            yield return StartLevel1();
            LevelManager level = Object.FindAnyObjectByType<LevelManager>();
            PauseMenu pause = Object.FindAnyObjectByType<PauseMenu>();
            Assert.IsNotNull(pause, "PauseMenu introuvable");

            // On fait rouler la bille.
            level.Board.SetSimulatedInput(new Vector2(1f, 0f));
            yield return new WaitForSeconds(0.8f);

            pause.Pause();
            Assert.AreEqual(0f, Time.timeScale, "La pause doit mettre Time.timeScale à 0");
            Vector3 frozenPosition = level.Ball.transform.position;
            float frozenTime = level.Timer.Elapsed;

            yield return new WaitForSecondsRealtime(1f);
            Assert.Less(Vector3.Distance(frozenPosition, level.Ball.transform.position), 1e-4f, "La bille a bougé pendant la pause");
            Assert.AreEqual(frozenTime, level.Timer.Elapsed, 1e-5f, "Le chronomètre a avancé pendant la pause");

            // Test 7 : Reprendre.
            pause.Resume();
            Assert.AreEqual(1f, Time.timeScale);
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(level.Timer.Elapsed, frozenTime + 0.4f, "Le chronomètre doit repartir");
            Assert.Greater(Vector3.Distance(frozenPosition, level.Ball.transform.position), 0.01f, "La bille doit repartir");
            level.Board.SetSimulatedInput(Vector2.zero);
        }

        // ------------------------------------------------------------------ Tests 8 et 9

        [UnityTest]
        public IEnumerator Test8_BestTime_ReplacedOnlyByShorter_AndTest9_SavedInPlayerPrefs()
        {
            yield return LoadSceneDirect("MainMenu");
            GameManager gm = GameManager.Instance;
            Assert.IsNotNull(gm);

            // Sauvegarde du vrai record pour le remettre à la fin du test.
            string key = gm.BestTimes.KeyFor(1);
            bool hadValue = PlayerPrefs.HasKey(key);
            float previous = PlayerPrefs.GetFloat(key);
            try
            {
                gm.BestTimes.Clear(1);
                Assert.IsTrue(gm.CompleteLevel(1, 50f, 0).IsNewRecord, "Premier temps = record");
                Assert.IsFalse(gm.CompleteLevel(1, 61f, 2).IsNewRecord, "Temps plus long : pas de record");
                LevelResult faster = gm.CompleteLevel(1, 44f, 1);
                Assert.IsTrue(faster.IsNewRecord, "Temps plus court : nouveau record");
                Assert.AreEqual(44f, faster.BestTime, 1e-4f);

                // Test 9 : la valeur est bien écrite dans PlayerPrefs (relue par une nouvelle instance).
                var reread = new BestTimeBook(new PlayerPrefsBestTimeStorage());
                Assert.IsTrue(reread.TryGetBest(1, out float stored));
                Assert.AreEqual(44f, stored, 1e-4f);
            }
            finally
            {
                if (hadValue) PlayerPrefs.SetFloat(key, previous);
                else PlayerPrefs.DeleteKey(key);
                PlayerPrefs.Save();
            }
        }
    }
}
