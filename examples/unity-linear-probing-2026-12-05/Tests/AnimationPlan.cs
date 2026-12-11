using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;

// 본문 시나리오를 실제 LinearProbingTable 호출로 실행하고 각 호출 직후의 칸 상태를 장면으로 기록한다.
// 칸 번호·탐사 횟수·결과가 본문 표와 다르면 계획 생성이 실패한다.
public static class AnimationPlan
{
    private const string Probe = "#B0781D", Empty = "#1F2B45", Used = "#36598A",
                         Deleted = "#6A4F86", Ok = "#2E7D4F", Fail = "#8A3B3B", Info = "#24324D";

    public static void Write(string path)
    {
        var steps = new List<object>();
        var naive = new LinearProbingTable(8, useTombstone: false);
        var table = new LinearProbingTable(8, useTombstone: true);

        steps.Add(Scene(table, "-", "-", "-", "-", null, -1, true,
            "빈 칸 8개. 키가 처음 갈 칸은 key % 8입니다."));

        int[] keys = { 3, 11, 19 };
        int[] expectSlot = { 3, 4, 5 };
        for (int k = 0; k < keys.Length; k++)
        {
            int slot = table.Set(keys[k], 100 + k);
            int slotNaive = naive.Set(keys[k], 100 + k);
            Program.Check(slot == expectSlot[k] && slotNaive == slot, $"Set({keys[k]}) slot {slot}");
            Program.Check(table.LastProbeCount == k + 1, $"Set({keys[k]}) probes {table.LastProbeCount}");
            steps.Add(Scene(table, $"Set({keys[k]})", "두 방식 공통", Path(table, keys[k]), $"[{slot}]에 저장", null, slot, true,
                k == 0 ? "Set(3): 3 % 8 = 3, [3]이 비어 있어 바로 저장"
                       : $"Set({keys[k]}): {keys[k]} % 8 = 3, 앞 칸이 차 있어 [{slot}]까지 밀려남"));
        }

        // 1) 칸을 그냥 비우는 테이블
        Program.Check(naive.Remove(11), "Naive remove 11");
        Program.Check(naive.LastProbeCount == 2 && naive.StateAt(4) == SlotState.Empty
                      && naive.Count == 2 && naive.DeletedSlots == 0, "Naive remove 11: probes 2, slot 4 empty");
        steps.Add(Scene(naive, "Remove(11)", "그냥 비우기", Path(naive, 11), "[4] = 빈 칸", null, 4, true,
            "그냥 비우기: Remove(11)이 [4]를 빈 칸으로 되돌림"));
        int lost = naive.IndexOf(19);
        Program.Check(lost == -1 && naive.LastProbeCount == 2 && naive.Count == 2, "Naive loses 19");
        steps.Add(Scene(naive, "IndexOf(19)", "그냥 비우기", Path(naive, 19), "없음 (오답)", 4, -1, false,
            "IndexOf(19): [4]가 빈 칸이라 멈춤. [5]의 19를 못 찾음"));

        // 2) 삭제 표시를 남기는 테이블
        Program.Check(table.Remove(11), "Tombstone remove 11");
        Program.Check(table.LastProbeCount == 2 && table.StateAt(4) == SlotState.Deleted
                      && table.Count == 2 && table.DeletedSlots == 1, "Tombstone remove 11: probes 2, slot 4 deleted");
        steps.Add(Scene(table, "Remove(11)", "삭제 표시", Path(table, 11), "[4] = 삭제", null, 4, true,
            "삭제 표시: Remove(11)이 [4]에 '삭제'를 남김"));
        int found = table.IndexOf(19);
        Program.Check(found == 5 && table.LastProbeCount == 3, "Tombstone finds 19");
        steps.Add(Scene(table, "IndexOf(19)", "삭제 표시", Path(table, 19), "[5]에서 찾음", null, found, true,
            "IndexOf(19): '삭제'는 건너뛰고 계속 탐사해 [5]에서 찾음"));

        // 이미 있는 키를 다시 넣을 때 앞의 삭제 칸에 중복 저장하지 않는다.
        int updated = table.Set(19, 200);
        Program.Check(updated == 5 && table.Count == 2 && table.DeletedSlots == 1 && table.LastProbeCount == 3,
            "Update 19 stays in slot 5");
        steps.Add(Scene(table, "Set(19, 200)", "삭제 표시", Path(table, 19), "[5] 값 덮어씀", null, updated, true,
            "Set(19): [4] 삭제 칸에 바로 넣지 않고 [5]의 기존 19를 갱신"));

        int reused = table.Set(27, 103);
        Program.Check(reused == 4 && table.LastProbeCount == 4 && table.DeletedSlots == 0 && table.Count == 3,
            "Set 27 reuses slot 4 after reaching empty slot 6");
        steps.Add(Scene(table, "Set(27)", "삭제 표시", Path(table, 27), "[4] 재사용", null, reused, true,
            "Set(27): [6] 빈 칸에서 없음을 확인한 뒤 [4] 삭제 칸을 재사용"));

        Program.Check(steps.Count == 10, "Scene count");
        var plan = new { title = "선형 탐사에서 삭제 표시가 필요한 이유", fps = 10, framesPerStep = 24, steps };
        File.WriteAllText(path, JsonSerializer.Serialize(plan, new JsonSerializerOptions {
            WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
    }

    // 선형 탐사이므로 직전 연산이 본 칸은 시작 칸부터 LastProbeCount개 연속이다.
    private static int[] Path(LinearProbingTable t, int key)
    {
        int n = t.LastProbeCount;
        return Enumerable.Range(0, n).Select(i => (t.HomeSlot(key) + i) % t.Capacity).ToArray();
    }

    private static object Scene(LinearProbingTable t, string op, string mode, object path, string result,
                                int? failSlot, int okSlot, bool success, string caption)
    {
        int[] probed = path as int[] ?? Array.Empty<int>();
        string pathText = path is int[] p ? string.Join("->", p) : path.ToString();
        Console.WriteLine($"TRACE: op={op} mode={mode} path={pathText} result={result} count={t.Count} deleted={t.DeletedSlots}");
        var nodes = new List<object>();
        for (int i = 0; i < t.Capacity; i++)
        {
            SlotState s = t.StateAt(i);
            string content = s == SlotState.Empty ? "빈 칸" : s == SlotState.Deleted ? "삭제" : t.KeyAt(i).ToString();
            string color = i == failSlot ? Fail
                         : i == okSlot ? Ok
                         : probed.Contains(i) ? Probe
                         : s == SlotState.Empty ? Empty : s == SlotState.Deleted ? Deleted : Used;
            nodes.Add(new { id = "slot" + i, label = $"[{i}]\n{content}", x = -5.25f + 1.5f * i, y = 1.25f,
                            width = 1.3f, height = 1.3f, color });
        }
        nodes.Add(new { id = "mode", label = "삭제 방식\n" + mode, x = -4.65f, y = -0.9f, width = 2.9f, height = 1.4f, color = Info });
        nodes.Add(new { id = "op", label = "연산\n" + op, x = -1.55f, y = -0.9f, width = 2.9f, height = 1.4f, color = Info });
        nodes.Add(new { id = "path", label = "확인한 칸\n" + pathText, x = 1.55f, y = -0.9f, width = 2.9f, height = 1.4f, color = Info });
        nodes.Add(new { id = "result", label = "결과\n" + result, x = 4.65f, y = -0.9f, width = 2.9f, height = 1.4f,
                        color = op == "-" ? Info : success ? Ok : Fail });
        return new { caption, nodes };
    }
}
