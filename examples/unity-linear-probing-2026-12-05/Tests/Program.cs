using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    private static int assertions;
    public static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception(message);
    }
    private static void Throws<T>(Action action) where T : Exception
    {
        try { action(); } catch (T) { Check(true, typeof(T).Name); return; }
        throw new Exception("Missing exception: " + typeof(T).Name);
    }

    // Occupied 칸 수가 Count와 같고, 같은 키가 두 칸에 있지 않은지.
    private static bool OccupiedKeysDistinct(LinearProbingTable t)
    {
        var seen = new HashSet<int>();
        int occupied = 0;
        for (int i = 0; i < t.Capacity; i++)
        {
            if (t.StateAt(i) != SlotState.Occupied) continue;
            occupied++;
            if (!seen.Add(t.KeyAt(i))) return false;
        }
        return occupied == t.Count;
    }

    public static void Main(string[] args)
    {
        // 1) 본문 시나리오: 같은 시작 칸 3에 모이는 3, 11, 19
        var naive = new LinearProbingTable(8, useTombstone: false);
        var table = new LinearProbingTable(8);
        foreach (var t in new[] { naive, table })
        {
            Check(t.Set(3, 100) == 3 && t.LastProbeCount == 1, "3 -> [3]");
            Check(t.Set(11, 101) == 4 && t.LastProbeCount == 2, "11 -> [4]");
            Check(t.Set(19, 102) == 5 && t.LastProbeCount == 3, "19 -> [5]");
            Check(t.Count == 3 && t.HomeSlot(19) == 3, "count 3");
        }
        Check(naive.Remove(11) && table.Remove(11), "remove 11");
        Check(!naive.TryGetValue(19, out _), "BUG reproduced: naive loses 19");
        Check(naive.Count == 2 && naive.StateAt(5) == SlotState.Occupied && naive.KeyAt(5) == 19, "19 is still stored");
        Check(table.TryGetValue(19, out int v19) && v19 == 102 && table.LastProbeCount == 3, "tombstone finds 19");
        Check(table.TryGetValue(3, out int v3) && v3 == 100, "3 still found");
        Check(!table.TryGetValue(11, out _), "11 removed");
        Check(!table.Remove(11), "second remove false");
        // 그냥 비운 테이블에 19를 다시 넣으면 [4]에 중복 저장된다(Count가 실제 키 수와 어긋남).
        Check(naive.Set(19, 999) == 4 && naive.Count == 3, "naive duplicate 19");
        Check(naive.KeyAt(4) == 19 && naive.KeyAt(5) == 19, "two slots hold 19");

        // 덮어쓰기는 기존 칸에서, 새 키는 빈 칸 확인 후 삭제 칸 재사용
        Check(table.Set(19, 200) == 5 && table.Count == 2 && table.DeletedSlots == 1, "update in place");
        Check(table.TryGetValue(19, out v19) && v19 == 200, "updated value");
        Check(table.Set(27, 103) == 4 && table.LastProbeCount == 4 && table.DeletedSlots == 0, "27 reuses [4]");
        Check(table.Remove(19) && !table.TryGetValue(19, out _), "no duplicate 19 left behind");
        Check(table.TryGetValue(27, out int v27) && v27 == 103, "27 found");

        // 2) 음수 키: C#의 %는 왼쪽 부호를 따른다
        Check(-5 % 8 == -5, "C# remainder keeps sign");
        var neg = new LinearProbingTable(8);
        Check(neg.HomeSlot(-5) == 3 && neg.HomeSlot(int.MinValue) == 0 && neg.HomeSlot(-1) == 7, "uint home slot");
        foreach (int k in new[] { -5, -1, int.MinValue, int.MaxValue, 0 }) neg.Set(k, k);
        foreach (int k in new[] { -5, -1, int.MinValue, int.MaxValue, 0 })
            Check(neg.TryGetValue(k, out int nv) && nv == k, "negative/edge key " + k);
        var nine = new LinearProbingTable(9);
        Check(nine.Capacity == 9 && nine.HomeSlot(-5) == (int)(4294967291u % 9u), "non power-of-two capacity");

        // 오버플로 검사 빌드: 이 테스트 프로젝트는 CheckForOverflowUnderflow=true로 컴파일된다.
        // unchecked 없이 음수 int를 uint로 바꾸면 OverflowException이 나는 환경임을 먼저 확인한다.
        int minusFive = -5;
        Throws<OverflowException>(() => { uint u = (uint)minusFive; GC.KeepAlive(u); });
        var chainedNeg = new ChainedTable(8);
        foreach (int k in new[] { -5, -1, int.MinValue }) chainedNeg.Set(k, k);
        foreach (int k in new[] { -5, -1, int.MinValue })
            Check(chainedNeg.TryGetValue(k, out int cn) && cn == k, "chained negative key " + k);

        // 2-1) 확장 기준과 기존 키 갱신: 칸 8, 살아 있는 키 4, 삭제 칸 2
        var grow = new LinearProbingTable(8);
        for (int k = 1; k <= 6; k++) grow.Set(k, k);
        Check(grow.Remove(5) && grow.Remove(6), "grow setup removes");
        Check(grow.Count == 4 && grow.DeletedSlots == 2 && grow.Capacity == 8, "grow setup state");
        // 기존 키 갱신은 재구성 검사보다 먼저 처리되므로 재구성하지 않는다.
        Check(grow.Set(1, 100) == 1 && grow.Capacity == 8 && grow.DeletedSlots == 2 && grow.Count == 4, "existing key no rebuild");
        Check(grow.TryGetValue(1, out int g1) && g1 == 100, "existing key updated");
        // 새 키: (4 + 2 + 1) * 4 > 8 * 3 이므로 재구성, count + 1 = 5 > 8 / 2 이므로 16칸.
        grow.Set(7, 7);
        Check(grow.Capacity == 16 && grow.DeletedSlots == 0 && grow.Count == 5, "new key rebuilds to 16");
        Check(OccupiedKeysDistinct(grow), "grow no duplicates");

        // 3) 생성자 검사
        Throws<ArgumentOutOfRangeException>(() => new LinearProbingTable(1));
        Throws<ArgumentOutOfRangeException>(() => new ChainedTable(0));

        // 4) 분리 연결법도 같은 시나리오에서 19를 잃지 않는다
        var chained = new ChainedTable(8);
        chained.Set(3, 100); chained.Set(11, 101); chained.Set(19, 102);
        Check(chained.Remove(11) && chained.TryGetValue(19, out int c19) && c19 == 102 && chained.Count == 2, "chained keeps 19");
        chained.Set(19, 200);
        Check(chained.Count == 2 && chained.TryGetValue(19, out c19) && c19 == 200, "chained update");

        // 5) 무작위 대조: Dictionary<int,int>와 같은 결과인지
        int maxCapacity = 0, maxProbes = 0, maxDeleted = 0;
        long ops = 0;
        foreach (int seed in new[] { 1, 2, 3, 4, 5 })
        {
            foreach (int keyRange in new[] { 4, 16, 64, 1000 })
            {
                var rng = new Random(seed * 7919 + keyRange);
                var reference = new Dictionary<int, int>();
                var probing = new LinearProbingTable(8);
                var chain = new ChainedTable(8);
                for (int step = 0; step < 20000; step++, ops++)
                {
                    // 8의 배수를 섞어 같은 시작 칸 충돌을 일부러 많이 만든다.
                    int key = rng.Next(2) == 0 ? rng.Next(-keyRange, keyRange) : rng.Next(-keyRange, keyRange) * 8;
                    int op = rng.Next(3);
                    if (op == 0)
                    {
                        int value = rng.Next();
                        reference[key] = value; probing.Set(key, value); chain.Set(key, value);
                    }
                    else if (op == 1)
                    {
                        bool r = reference.Remove(key);
                        Check(probing.Remove(key) == r && chain.Remove(key) == r, $"remove {key}");
                    }
                    bool has = reference.TryGetValue(key, out int expected);
                    Check(probing.TryGetValue(key, out int a) == has && (!has || a == expected), $"probing get {key}");
                    Check(chain.TryGetValue(key, out int b) == has && (!has || b == expected), $"chain get {key}");
                    maxProbes = Math.Max(maxProbes, probing.LastProbeCount);
                    Check(probing.Count == reference.Count && chain.Count == reference.Count, "count");
                    // 불변식: 살아 있는 키 + 삭제 칸은 3/4을 넘지 않으므로 빈 칸이 항상 남는다.
                    Check((probing.Count + probing.DeletedSlots) * 4 <= probing.Capacity * 3, "load bound");
                    maxCapacity = Math.Max(maxCapacity, probing.Capacity);
                    maxDeleted = Math.Max(maxDeleted, probing.DeletedSlots);
                }
                foreach (var pair in reference)
                    Check(probing.TryGetValue(pair.Key, out int x) && x == pair.Value, "final sweep");
                Check(OccupiedKeysDistinct(probing), "no duplicate keys in slots");
            }
        }
        Console.WriteLine($"PASS: {ops} random operations matched Dictionary<int,int> (max capacity {maxCapacity}, max deleted {maxDeleted}, max probes {maxProbes})");

        // 6) 그냥 비우기는 무작위 대조에서 실제로 어긋난다
        int naiveMismatch = 0;
        {
            var rng = new Random(42);
            var reference = new Dictionary<int, int>();
            var bad = new LinearProbingTable(64, useTombstone: false);
            for (int step = 0; step < 2000; step++)
            {
                int key = rng.Next(0, 12) * 64 + rng.Next(0, 2);  // 대부분 [0]과 [1]에서 시작
                if (rng.Next(3) == 0) { reference.Remove(key); bad.Remove(key); }
                else if (!reference.ContainsKey(key) && reference.Count < 20) { reference[key] = step; bad.Set(key, step); }
                foreach (int k in reference.Keys)
                    if (!bad.TryGetValue(k, out _)) naiveMismatch++;
            }
        }
        Check(naiveMismatch > 0, "naive table must diverge");
        Console.WriteLine($"PASS: naive removal lost existing keys in {naiveMismatch} lookups");

        // 7) 삭제와 추가를 반복해도 삭제 칸이 쌓여 탐사가 길어지지 않는다(Rebuild)
        var churn = new LinearProbingTable(8);
        for (int i = 0; i < 4; i++) churn.Set(i * 8, i);
        int churnMaxProbe = 0, churnMaxCapacity = 0;
        for (int i = 4; i < 10004; i++)
        {
            churn.Remove((i - 4) * 8);
            churn.Set(i * 8, i);  // 모두 시작 칸 [0]
            for (int j = i - 3; j <= i; j++)
            {
                Check(churn.TryGetValue(j * 8, out int cv) && cv == j, "churn get");
                churnMaxProbe = Math.Max(churnMaxProbe, churn.LastProbeCount);
            }
            churnMaxCapacity = Math.Max(churnMaxCapacity, churn.Capacity);
        }
        Check(churn.Count == 4, "churn count");
        Console.WriteLine($"PASS: churn 10000 remove+set with 4 live keys (max capacity {churnMaxCapacity}, max probes {churnMaxProbe})");

        // 8) 애니메이션 단계 기록
        string planPath = args.Length > 0 ? args[0] : Environment.GetEnvironmentVariable("BLOG_ANIMATION_PLAN");
        if (!string.IsNullOrEmpty(planPath))
        {
            AnimationPlan.Write(planPath);
            Console.WriteLine("PLAN: " + planPath);
        }
        Console.WriteLine($"PASS: {assertions} assertions total");
    }
}
