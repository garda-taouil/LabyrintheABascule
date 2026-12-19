using UnityEngine;

namespace Labyrinthe.EditorTools
{
    /// <summary>Apparence d'un niveau (bois, tapis, lumière).</summary>
    public sealed class LevelTheme
    {
        public string BoardWood;   // texture du fond du plateau
        public string WallWood;    // texture des murs
        public string FrameWood;   // texture du cadre
        public string Felt;        // tapis de la table
        public Color LightColor;
        public float LightIntensity;
        public Color AmbientSky;
        public Color AmbientEquator;
        public Color AmbientGround;
        public Color Background;
    }

    /// <summary>Description complète d'un niveau, utilisée par l'outil de construction.</summary>
    public sealed class LevelDefinition
    {
        public int Number;
        public string SceneName;
        public string Title;
        public string Difficulty;
        public LevelTheme Theme;
        public string[] Layout;

        public MazeData Parse() => MazeData.Parse(Layout);
    }

    /// <summary>
    /// Les trois labyrinthes du jeu, dessinés en caractères (format décrit dans MazeData).
    /// Légende : S départ · G arrivée · O trou · P pilier · 1..4 checkpoints.
    /// Les dessins sont vérifiés par le test EditMode « MazeLayoutTests » :
    /// chaque niveau a un chemin Départ → checkpoints dans l'ordre → Arrivée qui évite tous les trous.
    /// </summary>
    public static class MazeLayouts
    {
        /// <summary>Niveau 1 (facile) : 7 × 7 cases, un long serpentin, 3 trous, 2 checkpoints.</summary>
        public static readonly LevelDefinition Level1 = new LevelDefinition
        {
            Number = 1,
            SceneName = "Level1",
            Title = "Premiers pas",
            Difficulty = "Facile",
            Theme = new LevelTheme
            {
                BoardWood = "Maple", WallWood = "Walnut", FrameWood = "Wenge", Felt = "Green",
                LightColor = new Color(1f, 0.96f, 0.88f), LightIntensity = 1.6f,
                AmbientSky = new Color(0.55f, 0.60f, 0.68f), AmbientEquator = new Color(0.42f, 0.40f, 0.36f),
                AmbientGround = new Color(0.16f, 0.15f, 0.13f), Background = new Color(0.07f, 0.09f, 0.08f)
            },
            Layout = new[]
            {
                "+--+--+--+--+--+--+--+",
                "|  |               G |",
                "+  +  +--+--+--+--+  +",
                "|  |2 |           |  |",
                "+  +  +  +--+--+--+  +",
                "|  |  |              |",
                "+  +  +--+--+--+--+  +",
                "|O                |  |",
                "+  +  +--+--+--+  +  +",
                "|  |O |        |1 |  |",
                "+  +  +--+--+  +  +  +",
                "|  |           |  |  |",
                "+  +--+--+--+--+  +  +",
                "|S                 O |",
                "+--+--+--+--+--+--+--+",
            }
        };

        /// <summary>Niveau 2 (intermédiaire) : 9 × 9 cases, une salle avec pilier, 7 trous, 3 checkpoints.</summary>
        public static readonly LevelDefinition Level2 = new LevelDefinition
        {
            Number = 2,
            SceneName = "Level2",
            Title = "Le Sentier du Merisier",
            Difficulty = "Intermédiaire",
            Theme = new LevelTheme
            {
                BoardWood = "Cherry", WallWood = "Ash", FrameWood = "Wenge", Felt = "Navy",
                LightColor = new Color(1f, 0.93f, 0.84f), LightIntensity = 1.5f,
                AmbientSky = new Color(0.50f, 0.56f, 0.70f), AmbientEquator = new Color(0.40f, 0.38f, 0.40f),
                AmbientGround = new Color(0.13f, 0.13f, 0.16f), Background = new Color(0.06f, 0.07f, 0.11f)
            },
            Layout = new[]
            {
                "+--+--+--+--+--+--+--+--+--+",
                "| G|                       |",
                "+  +  +--+--+--+--+--+--+--+",
                "|    O     2   |           |",
                "+  +--+  +--+  +--+--+  +  +",
                "|  |     |  |  |        |  |",
                "+  +  +--+  +  +  +--+--+--+",
                "|  |  | O| O     P         |",
                "+  +  +  +  +  +  +--+--+  +",
                "|  |  |          O|     |  |",
                "+  +  +  +  +  +  +  +  +  +",
                "|  |  |  |       O|  |  |  |",
                "+  +  +  +  +--+  +  +  +  +",
                "|  |  | 1|        |  |  |  |",
                "+  +  +  +  +--+--+--+  +  +",
                "|    3|  |              | O|",
                "+--+--+  +--+--+--+--+--+  +",
                "|    O                    S|",
                "+--+--+--+--+--+--+--+--+--+",
            }
        };

        /// <summary>Niveau 3 (difficile) : 11 × 11 cases, trois salles piégées, 16 trous, 3 piliers, 4 checkpoints.</summary>
        public static readonly LevelDefinition Level3 = new LevelDefinition
        {
            Number = 3,
            SceneName = "Level3",
            Title = "Le Grand Dédale",
            Difficulty = "Difficile",
            Theme = new LevelTheme
            {
                BoardWood = "Walnut", WallWood = "Maple", FrameWood = "Wenge", Felt = "Burgundy",
                LightColor = new Color(1f, 0.90f, 0.80f), LightIntensity = 1.7f,
                AmbientSky = new Color(0.52f, 0.50f, 0.58f), AmbientEquator = new Color(0.40f, 0.34f, 0.32f),
                AmbientGround = new Color(0.14f, 0.11f, 0.11f), Background = new Color(0.09f, 0.06f, 0.07f)
            },
            Layout = new[]
            {
                "+--+--+--+--+--+--+--+--+--+--+--+",
                "|     |                        G |",
                "+--+  +  +--+--+--+  +--+--+--+--+",
                "|  |  |  |      O           4    |",
                "+  +  +  +  +--+  +  +--+--+--+  +",
                "|  |  |   O  O    |O |      O |  |",
                "+  +  +  +  +  +--+  +  +  +  +  +",
                "|  |  |O       |     |  |  |     |",
                "+  +  +  +  +  +  +--+  +  +  +  +",
                "|  |         O |  |     |  |  |O |",
                "+  +--+--+  +--+  +  +--+  +  +  +",
                "|  |        |     |  |  |  |  |  |",
                "+  +  +--+--+--+  +  +  +  +  +  +",
                "|     |   O  O |   O     O |  |  |",
                "+  +--+  +  +  +--+  +  +  +  +  +",
                "|  |   P  1           P    |3 |  |",
                "+  +  +  +  +--+--+  +  +  +  +  +",
                "|  |   P       |           |  |O |",
                "+  +  +--+--+  +  +  +--+  +  +  +",
                "|O |        |  |   O     O       |",
                "+  +--+--+--+  +  +--+--+--+--+  +",
                "|S             |   2             |",
                "+--+--+--+--+--+--+--+--+--+--+--+",
            }
        };

        public static LevelDefinition[] All => new[] { Level1, Level2, Level3 };
    }
}
