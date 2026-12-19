using System;
using System.Collections.Generic;
using UnityEngine;

namespace Labyrinthe.EditorTools
{
    /// <summary>Contenu d'une case du labyrinthe.</summary>
    public enum CellKind
    {
        Empty,
        Start,
        Goal,
        Hole,
        Pillar,
        Checkpoint
    }

    /// <summary>
    /// Labyrinthe lu depuis un dessin en caractères (voir MazeLayouts).
    ///
    /// Format : une grille de W × H cases, 2H+1 lignes de 3W+1 caractères.
    ///  - lignes paires   : « +--+  + » ; « -- » = mur au-dessus de la case ;
    ///  - lignes impaires : « |S |  O » ; « | » = mur à gauche de la case, puis 2 caractères de contenu :
    ///    S départ, G arrivée, O trou, P pilier, 1..9 checkpoints (dans l'ordre), espace = vide.
    /// La ligne 0 est le bord ÉLOIGNÉ du plateau (vu depuis la caméra), la colonne 0 le bord gauche.
    /// </summary>
    public sealed class MazeData
    {
        public int Width { get; }
        public int Height { get; }

        private readonly bool[,] topWalls;   // [ligne 0..H, colonne 0..W-1] : mur au-dessus de (r, c)
        private readonly bool[,] leftWalls;  // [ligne 0..H-1, colonne 0..W] : mur à gauche de (r, c)
        private readonly CellKind[,] cells;

        public Vector2Int Start { get; private set; } = new Vector2Int(-1, -1);
        public Vector2Int Goal { get; private set; } = new Vector2Int(-1, -1);
        public List<Vector2Int> Holes { get; } = new List<Vector2Int>();
        public List<Vector2Int> Pillars { get; } = new List<Vector2Int>();
        /// <summary>Checkpoints triés par numéro (1, 2, 3…).</summary>
        public SortedDictionary<int, Vector2Int> Checkpoints { get; } = new SortedDictionary<int, Vector2Int>();

        // Les Vector2Int sont utilisés comme (x = colonne, y = ligne).
        private MazeData(int width, int height)
        {
            Width = width;
            Height = height;
            topWalls = new bool[height + 1, width];
            leftWalls = new bool[height, width + 1];
            cells = new CellKind[height, width];
        }

        public static MazeData Parse(string[] lines)
        {
            if (lines == null || lines.Length < 3 || lines.Length % 2 == 0)
                throw new FormatException("Le dessin doit compter un nombre impair de lignes (2H+1).");

            int height = (lines.Length - 1) / 2;
            int lineLength = lines[0].Length;
            if ((lineLength - 1) % 3 != 0)
                throw new FormatException("Chaque ligne doit compter 3W+1 caractères.");
            int width = (lineLength - 1) / 3;

            var maze = new MazeData(width, height);

            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li];
                if (line.Length != lineLength)
                    throw new FormatException($"Ligne {li} : {line.Length} caractères au lieu de {lineLength}.");

                if (li % 2 == 0)
                {
                    int r = li / 2;
                    for (int c = 0; c < width; c++)
                        maze.topWalls[r, c] = line[3 * c + 1] == '-';
                }
                else
                {
                    int r = li / 2;
                    for (int c = 0; c <= width; c++)
                        maze.leftWalls[r, c] = line[3 * c] == '|';
                    for (int c = 0; c < width; c++)
                    {
                        string content = line.Substring(3 * c + 1, 2).Trim();
                        maze.ReadCell(content, c, r, li);
                    }
                }
            }

            if (maze.Start.x < 0) throw new FormatException("Aucun départ « S ».");
            if (maze.Goal.x < 0) throw new FormatException("Aucune arrivée « G ».");
            int expected = 1;
            foreach (int number in maze.Checkpoints.Keys)
            {
                if (number != expected)
                    throw new FormatException($"Checkpoints non consécutifs : {expected} manquant.");
                expected++;
            }
            return maze;
        }

        private void ReadCell(string content, int c, int r, int lineIndex)
        {
            var cell = new Vector2Int(c, r);
            if (content.Length == 0) { cells[r, c] = CellKind.Empty; return; }
            if (content.Length > 1) throw new FormatException($"Ligne {lineIndex}, case {c} : contenu « {content} » invalide.");

            char ch = content[0];
            switch (ch)
            {
                case 'S':
                    if (Start.x >= 0) throw new FormatException("Plusieurs départs « S ».");
                    Start = cell; cells[r, c] = CellKind.Start; break;
                case 'G':
                    if (Goal.x >= 0) throw new FormatException("Plusieurs arrivées « G ».");
                    Goal = cell; cells[r, c] = CellKind.Goal; break;
                case 'O':
                    Holes.Add(cell); cells[r, c] = CellKind.Hole; break;
                case 'P':
                    Pillars.Add(cell); cells[r, c] = CellKind.Pillar; break;
                default:
                    if (ch >= '1' && ch <= '9')
                    {
                        int number = ch - '0';
                        if (Checkpoints.ContainsKey(number)) throw new FormatException($"Checkpoint {number} en double.");
                        Checkpoints.Add(number, cell);
                        cells[r, c] = CellKind.Checkpoint;
                        break;
                    }
                    throw new FormatException($"Ligne {lineIndex}, case {c} : caractère « {ch} » inconnu.");
            }
        }

        public CellKind GetCell(Vector2Int cell) => cells[cell.y, cell.x];
        public bool HasTopWall(int row, int col) => topWalls[row, col];
        public bool HasLeftWall(int row, int col) => leftWalls[row, col];

        public bool IsInside(Vector2Int cell) => cell.x >= 0 && cell.y >= 0 && cell.x < Width && cell.y < Height;

        /// <summary>Vrai si on peut passer de « from » à la case voisine « to » sans traverser de mur.</summary>
        public bool CanMove(Vector2Int from, Vector2Int to)
        {
            if (!IsInside(from) || !IsInside(to)) return false;
            Vector2Int d = to - from;
            if (Mathf.Abs(d.x) + Mathf.Abs(d.y) != 1) return false;
            if (d.y == -1) return !topWalls[from.y, from.x];
            if (d.y == 1) return !topWalls[to.y, to.x];
            if (d.x == -1) return !leftWalls[from.y, from.x];
            return !leftWalls[to.y, to.x];
        }

        /// <summary>Plus court chemin (parcours en largeur) en évitant trous et piliers ; null si impossible.</summary>
        public List<Vector2Int> FindPath(Vector2Int from, Vector2Int to)
        {
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            previous[from] = from;
            Vector2Int[] steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                if (current == to) break;
                foreach (Vector2Int step in steps)
                {
                    Vector2Int next = current + step;
                    if (previous.ContainsKey(next) || !CanMove(current, next)) continue;
                    CellKind kind = GetCell(next);
                    if (kind == CellKind.Hole || kind == CellKind.Pillar) continue;
                    previous[next] = current;
                    queue.Enqueue(next);
                }
            }

            if (!previous.ContainsKey(to)) return null;
            var path = new List<Vector2Int>();
            for (Vector2Int c = to; c != from; c = previous[c]) path.Add(c);
            path.Add(from);
            path.Reverse();
            return path;
        }

        /// <summary>
        /// Longueur (en cases) du parcours Départ → checkpoint 1 → … → Arrivée, ou -1 s'il est impossible.
        /// </summary>
        public int SolutionLength()
        {
            var stops = new List<Vector2Int> { Start };
            stops.AddRange(Checkpoints.Values);
            stops.Add(Goal);

            int total = 0;
            for (int i = 0; i + 1 < stops.Count; i++)
            {
                List<Vector2Int> part = FindPath(stops[i], stops[i + 1]);
                if (part == null) return -1;
                total += part.Count - 1;
            }
            return total;
        }
    }
}
