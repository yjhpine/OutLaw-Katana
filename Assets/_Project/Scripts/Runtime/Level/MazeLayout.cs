using System;
using System.Collections.Generic;

namespace OutlawKatana
{
    /// <summary>
    /// 격자 미로. 모든 칸이 이어져 있고, 출구는 시작 칸에서 가장 먼 칸이다.
    /// Unity 타입에 의존하지 않는다.
    /// </summary>
    public sealed class MazeLayout
    {
        private static readonly int[] StepX = { 1, -1, 0, 0 };
        private static readonly int[] StepY = { 0, 0, 1, -1 };

        private readonly bool[] openEast;
        private readonly bool[] openNorth;
        private readonly int[] distance;

        public int Columns { get; }
        public int Rows { get; }
        public int StartX { get; private set; }
        public int StartY { get; private set; }
        public int ExitX { get; private set; }
        public int ExitY { get; private set; }

        private MazeLayout(int columns, int rows)
        {
            Columns = columns;
            Rows = rows;
            openEast = new bool[columns * rows];
            openNorth = new bool[columns * rows];
            distance = new int[columns * rows];
        }

        /// <summary>(x, y)와 (x + 1, y) 사이가 뚫려 있는가.</summary>
        public bool IsOpenEast(int x, int y) => x >= 0 && x < Columns - 1 && y >= 0 && y < Rows && openEast[Index(x, y)];

        /// <summary>(x, y)와 (x, y + 1) 사이가 뚫려 있는가.</summary>
        public bool IsOpenNorth(int x, int y) => x >= 0 && x < Columns && y >= 0 && y < Rows - 1 && openNorth[Index(x, y)];

        /// <summary>시작 칸에서 걸어서 몇 칸 떨어져 있는가.</summary>
        public int DistanceFromStart(int x, int y) => distance[Index(x, y)];

        public static MazeLayout Generate(int columns, int rows, Random rng, double loopChance)
        {
            if (columns < 2 || rows < 2)
            {
                throw new ArgumentException("미로는 최소 2x2여야 한다.");
            }

            var maze = new MazeLayout(columns, rows);
            maze.StartX = 0;
            maze.StartY = rng.Next(rows);
            maze.Carve(rng);
            maze.AddLoops(rng, loopChance);
            maze.MeasureDistances();
            return maze;
        }

        private int Index(int x, int y) => y * Columns + x;

        private bool Connected(int x, int y, int direction)
        {
            switch (direction)
            {
                case 0: return IsOpenEast(x, y);
                case 1: return IsOpenEast(x - 1, y);
                case 2: return IsOpenNorth(x, y);
                default: return IsOpenNorth(x, y - 1);
            }
        }

        private void Open(int x, int y, int direction)
        {
            switch (direction)
            {
                case 0: openEast[Index(x, y)] = true; break;
                case 1: openEast[Index(x - 1, y)] = true; break;
                case 2: openNorth[Index(x, y)] = true; break;
                default: openNorth[Index(x, y - 1)] = true; break;
            }
        }

        private bool InBounds(int x, int y) => x >= 0 && x < Columns && y >= 0 && y < Rows;

        // 깊이 우선 탐색으로 모든 칸을 한 번씩 잇는다.
        private void Carve(Random rng)
        {
            var visited = new bool[Columns * Rows];
            var stack = new Stack<int>();
            var order = new[] { 0, 1, 2, 3 };

            visited[Index(StartX, StartY)] = true;
            stack.Push(Index(StartX, StartY));

            while (stack.Count > 0)
            {
                int current = stack.Peek();
                int x = current % Columns;
                int y = current / Columns;

                for (int i = order.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }

                bool moved = false;
                foreach (int direction in order)
                {
                    int nx = x + StepX[direction];
                    int ny = y + StepY[direction];
                    if (!InBounds(nx, ny) || visited[Index(nx, ny)])
                    {
                        continue;
                    }

                    Open(x, y, direction);
                    visited[Index(nx, ny)] = true;
                    stack.Push(Index(nx, ny));
                    moved = true;
                    break;
                }

                if (!moved)
                {
                    stack.Pop();
                }
            }
        }

        // 벽 일부를 더 뚫어 길이 하나뿐인 미로가 되지 않게 한다.
        private void AddLoops(Random rng, double loopChance)
        {
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    if (x < Columns - 1 && !openEast[Index(x, y)] && rng.NextDouble() < loopChance)
                    {
                        openEast[Index(x, y)] = true;
                    }

                    if (y < Rows - 1 && !openNorth[Index(x, y)] && rng.NextDouble() < loopChance)
                    {
                        openNorth[Index(x, y)] = true;
                    }
                }
            }
        }

        private void MeasureDistances()
        {
            for (int i = 0; i < distance.Length; i++)
            {
                distance[i] = -1;
            }

            var queue = new Queue<int>();
            distance[Index(StartX, StartY)] = 0;
            queue.Enqueue(Index(StartX, StartY));
            int farthest = Index(StartX, StartY);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                int x = current % Columns;
                int y = current / Columns;

                if (distance[current] > distance[farthest])
                {
                    farthest = current;
                }

                for (int direction = 0; direction < 4; direction++)
                {
                    int nx = x + StepX[direction];
                    int ny = y + StepY[direction];
                    if (!InBounds(nx, ny) || distance[Index(nx, ny)] >= 0 || !Connected(x, y, direction))
                    {
                        continue;
                    }

                    distance[Index(nx, ny)] = distance[current] + 1;
                    queue.Enqueue(Index(nx, ny));
                }
            }

            ExitX = farthest % Columns;
            ExitY = farthest / Columns;
        }
    }
}
