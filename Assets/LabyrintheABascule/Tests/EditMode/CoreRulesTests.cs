using System;
using Labyrinthe.Core;
using NUnit.Framework;
using UnityEngine;

namespace Labyrinthe.Tests
{
    /// <summary>
    /// Tests EditMode des règles écrites en C# simple (aucun Play nécessaire).
    /// Fenêtre : Window > General > Test Runner > onglet EditMode > Run All.
    /// </summary>
    public class TiltMathTests
    {
        private const float Max = TiltMath.DefaultMaxAngle;

        [Test] // Test 1 (règle) : l'angle cible ne dépasse jamais ±15°, même avec une entrée trop forte
        public void TargetAngles_NeverExceedLimit_EvenWithCombinedInputs()
        {
            Vector2[] inputs =
            {
                new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(2f, 0f), new Vector2(0f, -5f),
                new Vector2(1f, 1f) + new Vector2(1f, 1f), // clavier + manette en même temps
                new Vector2(float.NaN, 3f), new Vector2(1000f, -1000f)
            };
            foreach (Vector2 input in inputs)
            {
                Vector2 angles = TiltMath.InputToTargetAngles(input, Max);
                Assert.LessOrEqual(Mathf.Abs(angles.x), Max + 1e-4f, $"entrée {input}");
                Assert.LessOrEqual(Mathf.Abs(angles.y), Max + 1e-4f, $"entrée {input}");
            }
        }

        [Test]
        public void Directions_AreMappedToTheRightAxes()
        {
            Vector2 forward = TiltMath.InputToTargetAngles(Vector2.up, Max);
            Vector2 right = TiltMath.InputToTargetAngles(Vector2.right, Max);
            Assert.AreEqual(Max, forward.x, 1e-4f, "Avant = rotation positive autour de X");
            Assert.AreEqual(0f, forward.y, 1e-4f);
            Assert.AreEqual(-Max, right.y, 1e-4f, "Droite = rotation négative autour de Z");

            // Vérification géométrique : vers l'avant, le bord éloigné (+Z) descend ; à droite, le bord +X descend.
            Assert.Less((Quaternion.Euler(forward.x, 0f, forward.y) * Vector3.forward).y, 0f);
            Assert.Less((Quaternion.Euler(right.x, 0f, right.y) * Vector3.right).y, 0f);
        }

        [Test]
        public void StepTowards_MovesAtMostMaxDelta()
        {
            Vector2 next = TiltMath.StepTowards(Vector2.zero, new Vector2(15f, -15f), 0.9f);
            Assert.AreEqual(0.9f, next.x, 1e-5f);
            Assert.AreEqual(-0.9f, next.y, 1e-5f);
        }

        [Test] // Simulation de 2 000 pas physiques avec des entrées aléatoires (et excessives)
        public void Simulation_RandomInputs_StaysWithinLimit()
        {
            var random = new System.Random(42);
            Vector2 angles = Vector2.zero;
            for (int i = 0; i < 2000; i++)
            {
                var input = new Vector2((float)(random.NextDouble() * 6 - 3), (float)(random.NextDouble() * 6 - 3));
                Vector2 target = TiltMath.InputToTargetAngles(input, Max);
                angles = TiltMath.ClampAngles(TiltMath.StepTowards(angles, target, 45f * 0.02f), Max);

                Vector3 euler = Quaternion.Euler(angles.x, 0f, angles.y).eulerAngles;
                Assert.LessOrEqual(Mathf.Abs(TiltMath.ToSignedAngle(euler.x)), Max + 1e-3f);
                Assert.LessOrEqual(Mathf.Abs(TiltMath.ToSignedAngle(euler.z)), Max + 1e-3f);
            }
        }
    }

    public class BestTimeBookTests
    {
        [Test] // Test 8 : le meilleur temps n'est remplacé que par un temps plus court
        public void BestTime_IsReplacedOnlyByShorterTime()
        {
            var book = new BestTimeBook(new MemoryBestTimeStorage());

            Assert.IsTrue(book.Submit(1, 50f), "Premier temps = record");
            Assert.IsFalse(book.Submit(1, 60f), "Plus lent : refusé");
            Assert.IsFalse(book.Submit(1, 50f), "Égal : refusé");
            Assert.IsTrue(book.Submit(1, 42.5f), "Plus rapide : accepté");

            Assert.IsTrue(book.TryGetBest(1, out float best));
            Assert.AreEqual(42.5f, best, 1e-4f);
        }

        [Test]
        public void InvalidTimes_AreRejected()
        {
            var book = new BestTimeBook(new MemoryBestTimeStorage());
            Assert.IsFalse(book.Submit(1, 0f));
            Assert.IsFalse(book.Submit(1, -3f));
            Assert.IsFalse(book.Submit(1, float.NaN));
            Assert.IsFalse(book.Submit(1, float.PositiveInfinity));
            Assert.IsFalse(book.TryGetBest(1, out _));
        }

        [Test]
        public void EachLevel_HasItsOwnKey()
        {
            var book = new BestTimeBook(new MemoryBestTimeStorage());
            book.Submit(1, 30f);
            book.Submit(2, 70f);
            Assert.AreEqual("Labyrinthe.BestTime.Level3", book.KeyFor(3));
            Assert.IsTrue(book.TryGetBest(1, out float b1));
            Assert.IsTrue(book.TryGetBest(2, out float b2));
            Assert.IsFalse(book.TryGetBest(3, out _));
            Assert.AreEqual(30f, b1);
            Assert.AreEqual(70f, b2);
            Assert.Throws<ArgumentOutOfRangeException>(() => book.KeyFor(0));
        }

        [Test] // Test 9 (partie automatique) : un nouveau BestTimeBook relit les valeurs écrites dans PlayerPrefs
        public void PlayerPrefs_ValuesAreReadBackByANewInstance()
        {
            const string prefix = "Labyrinthe.Tests.BestTime.Level";
            var writer = new BestTimeBook(new PlayerPrefsBestTimeStorage(), prefix);
            try
            {
                writer.Clear(1);
                Assert.IsTrue(writer.Submit(1, 12.34f));

                // Nouvelle instance = comme au redémarrage du jeu : rien n'est gardé en mémoire.
                var reader = new BestTimeBook(new PlayerPrefsBestTimeStorage(), prefix);
                Assert.IsTrue(reader.TryGetBest(1, out float best));
                Assert.AreEqual(12.34f, best, 1e-4f);
            }
            finally
            {
                writer.Clear(1);
            }
        }
    }

    public class CheckpointProgressTests
    {
        [Test] // Test 3 (règle) : la réapparition utilise le DERNIER checkpoint franchi, pas le premier
        public void Progress_KeepsTheLastReachedCheckpoint()
        {
            var progress = new CheckpointProgress(4); // départ + 3 checkpoints
            Assert.AreEqual(0, progress.LastReachedIndex);
            Assert.IsTrue(progress.Reach(1));
            Assert.IsTrue(progress.Reach(2));
            Assert.AreEqual(2, progress.LastReachedIndex);
            Assert.IsFalse(progress.Reach(1), "Revenir en arrière ne fait pas reculer");
            Assert.AreEqual(2, progress.LastReachedIndex);
        }

        [Test]
        public void Progress_RejectsInvalidIndices()
        {
            var progress = new CheckpointProgress(3);
            Assert.Throws<ArgumentOutOfRangeException>(() => progress.Reach(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => progress.Reach(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CheckpointProgress(0));
        }

        [Test]
        public void Reset_GoesBackToStart()
        {
            var progress = new CheckpointProgress(3);
            progress.Reach(2);
            progress.Reset();
            Assert.AreEqual(0, progress.LastReachedIndex);
        }
    }

    public class TimeFormatterTests
    {
        [TestCase(0f, "00:00.00")]
        [TestCase(5.25f, "00:05.25")]
        [TestCase(65.4321f, "01:05.43")]
        [TestCase(59.999f, "00:59.99")]
        [TestCase(600f, "10:00.00")]
        public void Format_GivesMinutesSecondsHundredths(float seconds, string expected)
        {
            Assert.AreEqual(expected, TimeFormatter.Format(seconds));
        }

        [Test]
        public void Format_InvalidValues_GiveEmpty()
        {
            Assert.AreEqual(TimeFormatter.Empty, TimeFormatter.Format(-1f));
            Assert.AreEqual(TimeFormatter.Empty, TimeFormatter.Format(float.NaN));
        }
    }
}
