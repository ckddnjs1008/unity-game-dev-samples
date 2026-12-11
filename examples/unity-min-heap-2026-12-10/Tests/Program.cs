using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public static class Program
{
    private static long assertions;
    public static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception("FAIL: " + message);
    }
    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { Check(true, typeof(T).Name); return; }
        throw new Exception("Missing exception: " + typeof(T).Name);
    }

    private static int Depth(int count) // 원소가 count개인 완전 이진 트리의 높이(간선 수)
    {
        int d = 0;
        while ((1 << (d + 1)) - 1 < count) d++;
        return d;
    }

    private static bool IsHeap(MinHeap<int> h)
    {
        for (int i = 1; i < h.Count; i++)
            if (h.PriorityAt((i - 1) / 2) > h.PriorityAt(i)) return false;
        return true;
    }

    // 독립 판정기: 변화가 없을 때까지 모든 칸을 이웃으로 갱신한다(벨만-포드 방식, 힙을 쓰지 않음).
    private static int[,] Relax(int[,] c, int sx, int sy)
    {
        int h = c.GetLength(0), w = c.GetLength(1);
        var best = new long[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) best[y, x] = long.MaxValue;
        best[sy, sx] = 0;
        bool changed = true;
        while (changed)
        {
            changed = false;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (best[y, x] == long.MaxValue) continue;
                    foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    {
                        if (nx < 0 || nx >= w || ny < 0 || ny >= h || c[ny, nx] <= 0) continue;
                        long next = best[y, x] + c[ny, nx];
                        if (next < best[ny, nx]) { best[ny, nx] = next; changed = true; }
                    }
                }
        }
        var result = new int[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            result[y, x] = best[y, x] == long.MaxValue ? GridPath.Unreachable : (int)best[y, x];
        return result;
    }

    private static bool Same(int[,] a, int[,] b) => a.Cast<int>().SequenceEqual(b.Cast<int>());

    public static void Main(string[] args)
    {
        string planPath = args.Length > 0 ? args[0] : Environment.GetEnvironmentVariable("BLOG_ANIMATION_PLAN");
        if (string.IsNullOrEmpty(planPath)) throw new ArgumentException("plan 경로를 첫 번째 인자나 BLOG_ANIMATION_PLAN으로 주세요.");

        // 1) 본문 예제: 5, 3, 8, 1, 4, 2
        int[] input = { 5, 3, 8, 1, 4, 2 };
        var good = new MinHeap<int>();
        var bad = new MinHeap<int>(pickSmallerChild: false);
        foreach (int v in input) { good.Push(v, v); bad.Push(v, v); }
        Check(AnimationPlan.State(good).SequenceEqual(new[] { 1, 3, 2, 5, 4, 8 }), "array after pushes");
        var goodOrder = new List<int>();
        var badOrder = new List<int>();
        while (good.TryPop(out int g, out int gp)) { Check(g == gp, "item==priority"); goodOrder.Add(g); }
        while (bad.TryPop(out int b, out _)) badOrder.Add(b);
        Check(goodOrder.SequenceEqual(new[] { 1, 2, 3, 4, 5, 8 }), "good order");
        Check(badOrder.SequenceEqual(new[] { 1, 3, 2, 5, 4, 8 }), "bad order " + string.Join(",", badOrder));
        Console.WriteLine($"PASS: example pops good=[{string.Join(",", goodOrder)}] bad=[{string.Join(",", badOrder)}]");

        // 빈 힙
        var empty = new MinHeap<string>();
        Check(!empty.TryPop(out string none, out int np) && none == null && np == 0 && empty.Count == 0, "empty pop");
        Check(!empty.TryPeek(out none, out np), "empty peek");
        empty.Push("a", 7);
        Check(empty.TryPeek(out none, out np) && none == "a" && np == 7 && empty.Count == 1, "peek keeps item");
        Check(empty.TryPop(out none, out np) && none == "a" && empty.Count == 0, "single pop");

        // 2) 같은 우선순위는 넣은 순서대로 나오지 않는다.
        var ties = new MinHeap<string>();
        ties.Push("A", 1); ties.Push("B", 1); ties.Push("C", 1);
        var tieOrder = new List<string>();
        while (ties.TryPop(out string s, out _)) tieOrder.Add(s);
        Check(string.Concat(tieOrder) == "ACB", "tie order " + string.Concat(tieOrder));
        Console.WriteLine("PASS: equal priorities pop as " + string.Join(",", tieOrder));

        // 3) 무작위 대조: 정렬된 참조 목록과 매 연산 비교, 교환 횟수 상한, 힙 규칙
        var rnd = new Random(20261210);
        int maxPushSwaps = 0, maxPopSwaps = 0, maxCount = 0;
        long ops = 0;
        foreach (int range in new[] { 3, 50, 1000 })
            for (int run = 0; run < 40; run++)
            {
                var heap = new MinHeap<int>();
                var reference = new List<int>();
                int swaps = 0;
                heap.Swapped = (a, b) => swaps++;
                for (int op = 0; op < 3000; op++, ops++)
                {
                    if (rnd.Next(100) < 55 || reference.Count == 0)
                    {
                        int p = rnd.Next(10) == 0 ? (rnd.Next(2) == 0 ? int.MinValue : int.MaxValue) : rnd.Next(-range, range);
                        swaps = 0;
                        heap.Push(p, p);
                        reference.Add(p);
                        Check(swaps <= Depth(heap.Count), "push swaps bound");
                        maxPushSwaps = Math.Max(maxPushSwaps, swaps);
                    }
                    else
                    {
                        int min = reference.Min();
                        int before = heap.Count;
                        swaps = 0;
                        Check(heap.TryPop(out int item, out int pr) && item == min && pr == min, "pop returns min");
                        reference.Remove(min);
                        Check(swaps <= Depth(before - 1) + 1, "pop swaps bound");
                        maxPopSwaps = Math.Max(maxPopSwaps, swaps);
                    }
                    Check(heap.Count == reference.Count, "count");
                    if (reference.Count > 0) Check(heap.TryPeek(out int top, out _) && top == reference.Min(), "peek");
                    Check(IsHeap(heap), "heap property");
                    maxCount = Math.Max(maxCount, heap.Count);
                }
            }
        Console.WriteLine($"PASS: {ops} random heap ops matched sorted reference (max count {maxCount}, max swaps push {maxPushSwaps} / pop {maxPopSwaps})");

        // 잘못된 SiftDown은 무작위 입력에서 최솟값이 아닌 값을 꺼낸다.
        int wrongPops = 0, badPops = 0;
        for (int run = 0; run < 200; run++)
        {
            var h = new MinHeap<int>(pickSmallerChild: false);
            var reference = new List<int>();
            for (int i = 0; i < 30; i++) { int p = rnd.Next(100); h.Push(p, p); reference.Add(p); }
            while (h.TryPop(out int item, out _))
            {
                badPops++;
                int min = reference.Min();
                if (item != min) wrongPops++;
                reference.Remove(item);
            }
        }
        Check(wrongPops > 0, "bad heap must fail sometimes");
        Console.WriteLine($"PASS: left-first sift-down popped a non-minimum {wrongPops} times in {badPops} pops");

        // 4) 본문 격자: 늪(5) 두 칸을 풀(1)이 둘러싼다. 시작 (0,0), 목표 (3,1)
        int[,] grid =
        {
            { 1, 1, 1, 1 },
            { 1, 5, 5, 1 },
            { 1, 1, 1, 1 },
        };
        var goodCost = GridPath.CostFrom(grid, 0, 0);
        var badCost = GridPath.CostFrom(grid, 0, 0, pickSmallerChild: false);
        Check(Same(goodCost, Relax(grid, 0, 0)), "article grid matches relax");
        Check(goodCost[1, 3] == 4 && badCost[1, 3] == 6, $"article grid goal {goodCost[1, 3]} / {badCost[1, 3]}");
        int diffCells = 0;
        for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++) if (goodCost[y, x] != badCost[y, x]) diffCells++;
        Check(diffCells == 1, "only goal differs");
        Console.WriteLine($"PASS: article grid goal (3,1) good={goodCost[1, 3]} bad={badCost[1, 3]}");

        // 5) 무작위 격자를 독립 판정기와 비교
        int grids = 0, badMismatch = 0;
        for (int run = 0; run < 3000; run++)
        {
            int h = rnd.Next(1, 9), w = rnd.Next(1, 9);
            var c = new int[h, w];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) c[y, x] = rnd.Next(5) == 0 ? 0 : rnd.Next(1, 10);
            int sx = rnd.Next(w), sy = rnd.Next(h);
            c[sy, sx] = rnd.Next(1, 10);
            var expected = Relax(c, sx, sy);
            Check(Same(GridPath.CostFrom(c, sx, sy), expected), "random grid " + run);
            if (!Same(GridPath.CostFrom(c, sx, sy, false), expected)) badMismatch++;
            grids++;
        }
        Check(badMismatch > 0, "bad heap grid mismatch exists");
        Console.WriteLine($"PASS: {grids} random grids matched relaxation; left-first heap was wrong on {badMismatch}");

        // 6) 인자 검사와 큰 비용
        Throws<ArgumentNullException>(() => GridPath.CostFrom(null, 0, 0));
        Throws<ArgumentOutOfRangeException>(() => GridPath.CostFrom(grid, 4, 0));
        Throws<ArgumentOutOfRangeException>(() => GridPath.CostFrom(grid, 0, -1));
        Throws<ArgumentException>(() => GridPath.CostFrom(new[,] { { 0, 1 } }, 0, 0));
        var walled = GridPath.CostFrom(new[,] { { 1, 0, 1 } }, 0, 0);
        Check(walled[0, 2] == GridPath.Unreachable && walled[0, 1] == GridPath.Unreachable, "walls unreachable");
        Throws<OverflowException>(() => GridPath.CostFrom(new[,] { { 1, int.MaxValue - 1, 5 } }, 0, 0));
        // 누적 비용이 정확히 int.MaxValue가 되는 경계: Unreachable로 숨기지 않고 예외를 낸다.
        Throws<OverflowException>(() => GridPath.CostFrom(new[,] { { 1, int.MaxValue - 1, 1 } }, 0, 0));
        Throws<OverflowException>(() => GridPath.CostFrom(new[,] { { 1, int.MaxValue } }, 0, 0));
        var edge = GridPath.CostFrom(new[,] { { 1, int.MaxValue - 2, 1 } }, 0, 0);
        Check(edge[0, 2] == int.MaxValue - 1, "largest representable cost");
        Console.WriteLine("PASS: cumulative cost int.MaxValue throws; int.MaxValue - 1 is returned");

        AnimationPlan.Write(planPath);
        Console.WriteLine("PASS: animation plan written to " + Path.GetFileName(planPath));
        Console.WriteLine($"PASS: {assertions} assertions total");
    }
}
