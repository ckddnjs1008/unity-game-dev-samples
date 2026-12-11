using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Unity -batchmode -quit -executeMethod HeapCheck.Run
// 본문 MinHeap.cs·GridPath.cs를 Unity 컴파일러로 빌드한 뒤 에디터(Mono)에서 본문 예제를 실행한다.
public static class HeapCheck
{
    public static void Run()
    {
        bool ok = true;
        string good = PopAll(new MinHeap<int>());
        string bad = PopAll(new MinHeap<int>(pickSmallerChild: false));
        Debug.Log("HEAP_CHECK smaller child: " + good);
        Debug.Log("HEAP_CHECK left first: " + bad);
        ok &= good == "1, 2, 3, 4, 5, 8" && bad == "1, 3, 2, 5, 4, 8";

        int[,] grid = { { 1, 1, 1, 1 }, { 1, 5, 5, 1 }, { 1, 1, 1, 1 } };
        int g = GridPath.CostFrom(grid, 0, 0)[1, 3];
        int b = GridPath.CostFrom(grid, 0, 0, pickSmallerChild: false)[1, 3];
        Debug.Log($"HEAP_CHECK cost to (3,1): smaller child = {g}, left first = {b}");
        ok &= g == 4 && b == 6;

        var ties = new MinHeap<string>();
        ties.Push("A", 1); ties.Push("B", 1); ties.Push("C", 1);
        var order = new List<string>();
        while (ties.TryPop(out string name, out _)) order.Add(name);
        Debug.Log("HEAP_CHECK same priority A, B, C -> " + string.Join(", ", order));
        ok &= string.Join(",", order) == "A,C,B";

        Debug.Log("HEAP_CHECK api=" + PlayerSettings.GetApiCompatibilityLevel(UnityEditor.Build.NamedBuildTarget.Standalone)
                  + " unity=" + Application.unityVersion);
        Debug.Log(ok ? "HEAP_CHECK_OK" : "HEAP_CHECK_FAIL");
        EditorApplication.Exit(ok ? 0 : 1);
    }

    private static string PopAll(MinHeap<int> heap)
    {
        foreach (int v in new[] { 5, 3, 8, 1, 4, 2 }) heap.Push(v, v);
        var popped = new List<int>();
        while (heap.TryPop(out int item, out _)) popped.Add(item);
        return string.Join(", ", popped);
    }
}
