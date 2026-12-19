using Labyrinthe.EditorTools;
using NUnit.Framework;

namespace Labyrinthe.Tests
{
    /// <summary>
    /// Vérifie que les trois labyrinthes sont de vrais parcours jouables
    /// et que la difficulté augmente d'un niveau à l'autre.
    /// </summary>
    public class MazeLayoutTests
    {
        [Test]
        public void AllLayouts_ParseAndAreSolvableThroughCheckpointsInOrder()
        {
            foreach (LevelDefinition def in MazeLayouts.All)
            {
                MazeData maze = def.Parse();
                Assert.Greater(maze.SolutionLength(), 0, $"{def.SceneName} : pas de chemin Départ → checkpoints → Arrivée");
                Assert.GreaterOrEqual(maze.Checkpoints.Count, 2, $"{def.SceneName} : au moins 2 checkpoints");
                Assert.Greater(maze.Holes.Count, 0, $"{def.SceneName} : au moins un trou");
            }
        }

        [Test]
        public void Difficulty_IncreasesFromLevel1ToLevel3()
        {
            MazeData l1 = MazeLayouts.Level1.Parse();
            MazeData l2 = MazeLayouts.Level2.Parse();
            MazeData l3 = MazeLayouts.Level3.Parse();

            Assert.Less(l1.Width * l1.Height, l2.Width * l2.Height, "Taille 1 < 2");
            Assert.Less(l2.Width * l2.Height, l3.Width * l3.Height, "Taille 2 < 3");
            Assert.Less(l1.Holes.Count, l2.Holes.Count, "Trous 1 < 2");
            Assert.Less(l2.Holes.Count, l3.Holes.Count, "Trous 2 < 3");
            Assert.Less(l1.SolutionLength(), l2.SolutionLength(), "Parcours 1 < 2");
            Assert.Less(l2.SolutionLength(), l3.SolutionLength(), "Parcours 2 < 3");
        }

        [Test]
        public void StartGoalAndCheckpoints_AreNeverOnAHole()
        {
            foreach (LevelDefinition def in MazeLayouts.All)
            {
                MazeData maze = def.Parse();
                Assert.AreEqual(CellKind.Start, maze.GetCell(maze.Start));
                Assert.AreEqual(CellKind.Goal, maze.GetCell(maze.Goal));
                foreach (var cp in maze.Checkpoints.Values)
                    Assert.AreEqual(CellKind.Checkpoint, maze.GetCell(cp));
            }
        }

        [Test]
        public void MenuValidation_ReportsNoError()
        {
            Assert.IsNull(LabyrintheMenu.ValidateLayouts());
        }
    }
}
