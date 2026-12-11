using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;

// 본문 예제(5, 3, 8, 1, 4, 2를 넣고 두 번 꺼내기)를 실제 MinHeap으로 실행하고,
// Push 직후와 Pop 도중의 교환(Swapped 콜백) 직후 배열 상태를 장면으로 기록한다.
// 배열 상태나 꺼낸 값이 본문 표와 다르면 계획 생성이 실패한다.
public static class AnimationPlan
{
    private const string Normal = "#36598A", Added = "#2E7D4F", Moved = "#B0781D", Broken = "#8A3B3B",
                         Info = "#24324D", Line = "#3A4A66", Index = "#1A2438";

    private static readonly float[] TreeX = { -3.2f, -4.6f, -1.8f, -5.3f, -3.9f, -2.5f };
    private static readonly float[] TreeY = { 1.5f, 0.3f, 0.3f, -0.9f, -0.9f, -0.9f };

    public static void Write(string path)
    {
        var steps = new List<object>();
        int[] input = { 5, 3, 8, 1, 4, 2 };

        // 1) 올바른 힙에 6개 넣기
        var good = new MinHeap<int>();
        var popped = new List<int>();
        int[][] expectedAfterPush =
        {
            new[] { 5 }, new[] { 3, 5 }, new[] { 3, 5, 8 }, new[] { 1, 3, 8, 5 },
            new[] { 1, 3, 8, 5, 4 }, new[] { 1, 3, 2, 5, 4, 8 },
        };
        for (int k = 0; k < input.Length; k++)
        {
            var climb = new List<int> { k };
            good.Swapped = (a, b) => climb.Add(Math.Min(a, b));
            good.Push(input[k], input[k]);
            good.Swapped = null;
            int[] state = State(good);
            Program.Check(state.SequenceEqual(expectedAfterPush[k]), $"push {input[k]} -> {string.Join(",", state)}");
            string route = climb.Count == 1 ? $"[{k}]에 그대로 둠" : string.Join("→", climb.Select(i => $"[{i}]")) + "로 올라감";
            steps.Add(Scene(state, "올바른 힙", popped, added: input[k], moved: climb.Count > 1 ? input[k] : (int?)null,
                broken: null, caption: $"Push({input[k]}): 끝 칸 [{k}]에 넣음 → {route}"));
        }

        // 2) 올바른 힙에서 Pop 두 번
        var snapshots = new List<(int a, int b, int[] state)>();
        good.Swapped = (a, b) => snapshots.Add((a, b, State(good)));
        Program.Check(good.TryPop(out int first, out _) && first == 1, "good pop 1");
        good.Swapped = null;
        Program.Check(snapshots.Count == 2, "good pop swaps " + snapshots.Count);
        Program.Check(snapshots[0].state.SequenceEqual(new[] { 8, 3, 2, 5, 4, 1 }), "good pop: last to root");
        steps.Add(Scene(snapshots[0].state, "올바른 힙", popped, 1, 8, null,
            "Pop(): 루트 1과 끝 칸 8을 맞바꿈. 1은 끝에서 빠질 차례"));
        popped.Add(first);
        Program.Check(snapshots[1].a == 0 && snapshots[1].b == 2 && snapshots[1].state.SequenceEqual(new[] { 2, 3, 8, 5, 4 }),
            "good pop: swap with smaller child 2");
        Program.Check(State(good).SequenceEqual(new[] { 2, 3, 8, 5, 4 }), "good after pop 1");
        steps.Add(Scene(snapshots[1].state, "올바른 힙", popped, null, 8, null,
            "1을 꺼냄. 8의 자식 3과 2 중 더 작은 2와 교환 → 루트는 2"));

        snapshots.Clear();
        good.Swapped = (a, b) => snapshots.Add((a, b, State(good)));
        Program.Check(good.TryPop(out int second, out _) && second == 2, "good pop 2");
        good.Swapped = null;
        popped.Add(second);
        int[] goodState = State(good);
        Program.Check(goodState.SequenceEqual(new[] { 3, 4, 8, 5 }), "good after pop 2: " + string.Join(",", goodState));
        steps.Add(Scene(goodState, "올바른 힙", popped, null, null, null,
            "다음 Pop(): 2가 나옴. 꺼낸 순서 1, 2"));

        // 3) 같은 6개를 '왼쪽 자식부터 보는' 힙에 넣고 Pop 두 번
        var bad = new MinHeap<int>(pickSmallerChild: false);
        var badPopped = new List<int>();
        foreach (int v in input) bad.Push(v, v);
        Program.Check(State(bad).SequenceEqual(expectedAfterPush[5]), "bad heap same after pushes");
        steps.Add(Scene(State(bad), "잘못된 힙", badPopped, null, null, null,
            "잘못된 힙에 같은 6개를 넣음. 넣는 과정은 같아서 배열도 같음"));

        snapshots.Clear();
        bad.Swapped = (a, b) => snapshots.Add((a, b, State(bad)));
        Program.Check(bad.TryPop(out int badFirst, out _) && badFirst == 1, "bad pop 1");
        bad.Swapped = null;
        badPopped.Add(badFirst);
        Program.Check(snapshots.Count == 3, "bad pop swaps " + snapshots.Count);
        Program.Check(snapshots[1].a == 0 && snapshots[1].b == 1 && snapshots[1].state.SequenceEqual(new[] { 3, 8, 2, 5, 4 }),
            "bad pop: swap with left 3");
        steps.Add(Scene(snapshots[1].state, "잘못된 힙", badPopped, null, 8, null,
            "1을 꺼냄. 왼쪽 3이 8보다 작다는 것만 보고 교환(오른쪽 2는 안 봄)"));
        Program.Check(snapshots[2].a == 1 && snapshots[2].b == 3 && snapshots[2].state.SequenceEqual(new[] { 3, 5, 2, 8, 4 }),
            "bad pop: swap with left 5");
        Program.Check(Violations(State(bad)).SequenceEqual(new[] { 2, 4 }), "bad violations at [2], [4]");
        steps.Add(Scene(snapshots[2].state, "잘못된 힙", badPopped, null, 8, new[] { 3, 2, 5, 4 },
            "다시 왼쪽 5와 교환. 3 아래에 2, 5 아래에 4: 부모가 자식보다 큼"));

        Program.Check(bad.TryPop(out int badSecond, out _) && badSecond == 3, "bad pop 2 returns 3");
        badPopped.Add(badSecond);
        steps.Add(Scene(State(bad), "잘못된 힙", badPopped, null, null, Pairs(State(bad)),
            "다음 Pop(): 2가 남아 있는데 3이 먼저 나옴. 꺼낸 순서 1, 3"));

        Program.Check(steps.Count == 13, "scene count " + steps.Count);
        var plan = new { title = "최소 힙: 더 작은 자식과 바꿔야 하는 이유", fps = 10, framesPerStep = 16, steps };
        File.WriteAllText(path, JsonSerializer.Serialize(plan, new JsonSerializerOptions {
            WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
    }

    internal static int[] State(MinHeap<int> h) => Enumerable.Range(0, h.Count).Select(h.PriorityAt).ToArray();

    // 부모보다 작은 자식이 있는 칸 번호
    internal static int[] Violations(int[] s) =>
        Enumerable.Range(1, Math.Max(0, s.Length - 1)).Where(i => s[(i - 1) / 2] > s[i]).ToArray();

    private static int[] Pairs(int[] s) =>
        Violations(s).SelectMany(i => new[] { s[(i - 1) / 2], s[i] }).Distinct().ToArray();

    private static object Scene(int[] state, string mode, List<int> popped, int? added, int? moved, int[] broken, string caption)
    {
        Console.WriteLine($"TRACE: mode={mode} heap=[{string.Join(",", state)}] popped=[{string.Join(",", popped)}] | {caption}");
        var nodes = new List<object>();
        string ColorOf(int v) => broken != null && broken.Contains(v) ? Broken
                               : v == added ? Added : v == moved ? Moved : Normal;
        for (int i = 0; i < state.Length; i++)
        {
            int v = state[i];
            nodes.Add(new { id = "t" + v, label = v.ToString(), x = TreeX[i], y = TreeY[i], width = 0.9f, height = 0.7f, color = ColorOf(v) });
            nodes.Add(new { id = "a" + v, label = v.ToString(), x = 0.7f + 0.95f * i, y = 1.5f, width = 0.85f, height = 0.7f, color = ColorOf(v) });
        }
        for (int i = 0; i < 6; i++)
            nodes.Add(new { id = "idx" + i, label = $"[{i}]", x = 0.7f + 0.95f * i, y = 0.95f, width = 0.85f, height = 0.32f, color = Index });
        nodes.Add(new { id = "mode", label = mode == "올바른 힙" ? "올바른 힙: 더 작은 자식과 교환" : "잘못된 힙: 왼쪽 자식부터 보고 교환",
                        x = 3.0f, y = 0.15f, width = 5.6f, height = 0.6f, color = mode == "올바른 힙" ? Info : "#4A2E3A" });
        nodes.Add(new { id = "poppedLabel", label = "꺼낸 순서", x = 1.0f, y = -0.9f, width = 1.6f, height = 0.6f, color = Info });
        for (int k = 0; k < popped.Count; k++)
            nodes.Add(new { id = "t" + popped[k], label = popped[k].ToString(), x = 2.35f + 0.85f * k, y = -0.9f,
                            width = 0.7f, height = 0.6f,
                            color = state.Any(v => v < popped[k]) ? Broken : Added }); // 더 작은 값이 남았는데 먼저 나오면 붉은색
        // 트리 연결선(꺾은선). 노드보다 뒤에 그리도록 마지막에 넣는다.
        for (int child = 1; child < state.Length; child++)
        {
            int parent = (child - 1) / 2;
            float px = TreeX[parent], py = TreeY[parent], cx = TreeX[child], cy = TreeY[child];
            float mid = (py + cy) / 2;
            nodes.Add(new { id = $"e{child}v", label = "", x = cx, y = (mid + cy) / 2, width = 0.06f, height = mid - cy, color = Line });
            nodes.Add(new { id = $"e{child}h", label = "", x = (px + cx) / 2, y = mid, width = Math.Abs(px - cx) + 0.06f, height = 0.06f, color = Line });
            nodes.Add(new { id = $"e{parent}p", label = "", x = px, y = (py + mid) / 2, width = 0.06f, height = py - mid, color = Line });
        }
        // 같은 id가 두 번 들어가지 않게 부모 세로선 중복을 제거한다.
        var unique = nodes.GroupBy(n => (string)n.GetType().GetProperty("id").GetValue(n)).Select(g => g.First()).ToList();
        return new { caption, nodes = unique };
    }
}
