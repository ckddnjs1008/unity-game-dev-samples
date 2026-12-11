using System;

// 칸마다 들어가는 비용이 다른 격자에서 시작 칸부터 각 칸까지의 최소 비용(다익스트라).
public static class GridPath
{
    public const int Unreachable = int.MaxValue;

    // costs[y, x]: 그 칸에 들어갈 때 드는 비용. 0 이하는 벽이다. 시작 칸의 비용은 세지 않는다.
    public static int[,] CostFrom(int[,] costs, int startX, int startY, bool pickSmallerChild = true)
    {
        if (costs == null) throw new ArgumentNullException(nameof(costs));
        int height = costs.GetLength(0), width = costs.GetLength(1);
        if (startX < 0 || startX >= width) throw new ArgumentOutOfRangeException(nameof(startX));
        if (startY < 0 || startY >= height) throw new ArgumentOutOfRangeException(nameof(startY));
        if (costs[startY, startX] <= 0) throw new ArgumentException("시작 칸이 벽입니다.", nameof(costs));

        var best = new int[height, width];
        var done = new bool[height, width];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                best[y, x] = Unreachable;

        var open = new MinHeap<(int x, int y)>(pickSmallerChild);
        best[startY, startX] = 0;
        open.Push((startX, startY), 0);
        int[] dx = { 1, -1, 0, 0 };
        int[] dy = { 0, 0, 1, -1 };

        while (open.TryPop(out var cell, out int cost))
        {
            // 간선마다 비용이 다른 그래프로 바꿔 쓰면 같은 칸이 여러 번 들어갈 수 있다.
            // 그때 남은 예전 항목은 여기서 건너뛴다.
            if (done[cell.y, cell.x]) continue;
            done[cell.y, cell.x] = true; // 힙에서 처음 나온 비용을 이 칸의 최소 비용으로 확정한다.

            for (int d = 0; d < 4; d++)
            {
                int nx = cell.x + dx[d], ny = cell.y + dy[d];
                if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                if (costs[ny, nx] <= 0 || done[ny, nx]) continue;
                int next = checked(cost + costs[ny, nx]);
                // int.MaxValue는 Unreachable 표시라서 실제 비용으로 쓸 수 없다.
                if (next == Unreachable) throw new OverflowException("누적 비용이 int.MaxValue - 1을 넘었습니다.");
                if (next < best[ny, nx])
                {
                    best[ny, nx] = next;
                    open.Push((nx, ny), next);
                }
            }
        }
        return best;
    }
}
