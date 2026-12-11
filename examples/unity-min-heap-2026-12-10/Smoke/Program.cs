using System;
using System.Collections.Generic;

public static class Program
{
    public static void Main()
    {
        int[] input = { 5, 3, 8, 1, 4, 2 };
        Console.WriteLine("smaller child: " + PopAll(new MinHeap<int>(), input));
        Console.WriteLine("left first:    " + PopAll(new MinHeap<int>(pickSmallerChild: false), input));

        // 풀(1)이 늪(5) 두 칸을 둘러싼 격자. 시작 (0,0), 목표 (3,1)
        int[,] grid =
        {
            { 1, 1, 1, 1 },
            { 1, 5, 5, 1 },
            { 1, 1, 1, 1 },
        };
        int good = GridPath.CostFrom(grid, 0, 0)[1, 3];
        int bad = GridPath.CostFrom(grid, 0, 0, pickSmallerChild: false)[1, 3];
        Console.WriteLine($"cost to (3,1): smaller child = {good}, left first = {bad}");

        var ties = new MinHeap<string>();
        ties.Push("A", 1);
        ties.Push("B", 1);
        ties.Push("C", 1);
        var order = new List<string>();
        while (ties.TryPop(out string name, out _)) order.Add(name);
        Console.WriteLine("same priority A, B, C -> " + string.Join(", ", order));
    }

    private static string PopAll(MinHeap<int> heap, int[] values)
    {
        foreach (int v in values) heap.Push(v, v);
        var popped = new List<int>();
        while (heap.TryPop(out int item, out _)) popped.Add(item);
        return string.Join(", ", popped);
    }
}
