using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    private static long assertions;

    public static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception("FAIL: " + message);
    }

    private sealed class Stub : BtNode
    {
        public NodeStatus Result;
        public int Ticks, Aborts;
        public Stub(NodeStatus result) : base("stub") { Result = result; }
        protected override NodeStatus OnTick(float dt) { Ticks++; return Result; }
        protected override void OnAbort() { Aborts++; }
    }

    // 목적지에 이미 있으면 바로 Success를 돌려주는 이동. 매 틱 다시 물어도 처음으로 돌아가지 않는다.
    private sealed class MoveTo : BtNode
    {
        private int position;
        public MoveTo() : base("이동") { }
        protected override NodeStatus OnTick(float dt)
        {
            if (position >= 2) return NodeStatus.Success;
            position++;
            return NodeStatus.Running;
        }
    }

    // Mixed 트리와 별도로 쓴 기대 동작. BehaviorTree.cs의 코드를 쓰지 않는다.
    private sealed class Reference
    {
        public string State = "(없음)";
        private float elapsed;
        public void Step(bool visible, float dt)
        {
            string first = visible ? "조준" : "이동", second = visible ? "사격" : "둘러보기";
            float firstTime = visible ? 1f : 2f;
            if (State == first)
            {
                elapsed += dt;
                if (elapsed >= firstTime) { State = second; elapsed = 0f; }
            }
            else if (State == second)
            {
                elapsed += dt;
                if (elapsed >= 2f) State = "(없음)";
            }
            else { State = first; elapsed = 0f; }
        }
    }

    public static string NameOf(BtNode tree) => tree.RunningLeaf?.Name ?? "(없음)";
    public static bool VisibleAt(int tick) => tick >= 4 && tick <= 6;

    public static string[] Trace(Func<Func<bool>, BtNode> build)
    {
        bool visible = false;
        BtNode tree = build(() => visible);
        var names = new string[11];
        for (int t = 1; t <= 11; t++) { visible = VisibleAt(t); tree.Tick(1f); names[t - 1] = NameOf(tree); }
        return names;
    }

    private static void Throws<T>(Action a, string name) where T : Exception
    {
        bool thrown = false;
        try { a(); } catch (T) { thrown = true; }
        Check(thrown, name);
    }

    public static void Main(string[] args)
    {
        // 1. 자식 3개의 모든 결과 조합: 반환값과 실행한 자식 수
        var all = new[] { NodeStatus.Success, NodeStatus.Failure, NodeStatus.Running };
        foreach (var a in all) foreach (var b in all) foreach (var c in all)
            foreach (bool sequence in new[] { true, false })
                foreach (Resume resume in new[] { Resume.FromFirst, Resume.FromRunning })
                {
                    var kids = new[] { new Stub(a), new Stub(b), new Stub(c) };
                    BtNode node = sequence ? new Sequence("n", resume, kids) : (BtNode)new Selector("n", resume, kids);
                    NodeStatus pass = sequence ? NodeStatus.Success : NodeStatus.Failure;
                    int stop = Array.FindIndex(kids, k => k.Result != pass);
                    Check(node.Tick(0f) == (stop < 0 ? pass : kids[stop].Result), "반환값");
                    for (int i = 0; i < 3; i++) Check(kids[i].Ticks == (stop < 0 || i <= stop ? 1 : 0), "실행한 자식");
                }

        // 2. 두 번째 틱의 시작 위치와 중단
        var x = new Stub(NodeStatus.Failure); var y = new Stub(NodeStatus.Running);
        var reactive = new Selector("s", Resume.FromFirst, x, y);
        reactive.Tick(0f); x.Result = NodeStatus.Running; reactive.Tick(0f);
        Check(x.Ticks == 2 && y.Ticks == 1 && y.Aborts == 1 && !y.IsRunning && reactive.RunningLeaf == x, "FromFirst 중단");
        reactive.Abort(); reactive.Abort();
        Check(x.Aborts == 1 && reactive.RunningLeaf == null, "Abort는 한 번만 전달");
        x = new Stub(NodeStatus.Failure); y = new Stub(NodeStatus.Running);
        var memory = new Selector("s", Resume.FromRunning, x, y);
        memory.Tick(0f); x.Result = NodeStatus.Running; memory.Tick(0f);
        Check(x.Ticks == 1 && y.Ticks == 2 && y.Aborts == 0, "FromRunning 이어서 실행");

        // 3. 본문 표
        string[] first = Trace(see => GuardTree.Uniform(Resume.FromFirst, see));
        string[] running = Trace(see => GuardTree.Uniform(Resume.FromRunning, see));
        string[] mixed = Trace(see => GuardTree.Mixed(see));
        Check(string.Join(" ", first) == "이동 이동 둘러보기 조준 사격 조준 이동 이동 둘러보기 이동 이동", "FromFirst 추적");
        Check(string.Join(" ", running) == "이동 이동 둘러보기 둘러보기 (없음) 조준 사격 사격 (없음) 이동 이동", "FromRunning 추적");
        Check(string.Join(" ", mixed) == "이동 이동 둘러보기 조준 사격 사격 이동 이동 둘러보기 둘러보기 (없음)", "Mixed 추적");

        // 4. 길이 14의 모든 보임/안 보임 입력열, 1초 간격
        const int length = 14;
        int firstFinished = 0, memoryHiddenAttack = 0, memoryIgnored = 0;
        for (int mask = 0; mask < 1 << length; mask++)
        {
            bool visible = false, flash = false;
            BtNode good = GuardTree.Mixed(() => visible, on => { Check(flash != on, "화염 켜기/끄기 짝"); flash = on; });
            BtNode restart = GuardTree.Uniform(Resume.FromFirst, () => visible);
            BtNode sticky = GuardTree.Uniform(Resume.FromRunning, () => visible);
            var expected = new Reference();
            bool hiddenAttack = false, ignored = false, finished = false;
            for (int t = 0; t < length; t++)
            {
                visible = (mask >> t & 1) != 0;
                good.Tick(1f); expected.Step(visible, 1f);
                Check(NameOf(good) == expected.State, "전수 대조");
                Check(flash == (NameOf(good) == "사격"), "사격 중에만 화염");
                finished |= restart.Tick(1f) == NodeStatus.Success;
                sticky.Tick(1f);
                string s = NameOf(sticky);
                hiddenAttack |= !visible && (s == "조준" || s == "사격");
                ignored |= visible && (s == "이동" || s == "둘러보기");
            }
            if (finished) firstFinished++;
            if (hiddenAttack) memoryHiddenAttack++;
            if (ignored) memoryIgnored++;
            good.Abort();
            Check(!flash && good.RunningLeaf == null, "트리 전체 중단");
        }
        Check(firstFinished == 0, "모두 FromFirst는 공격·순찰을 끝내지 못함");
        Console.WriteLine($"전수 {1 << length}개: FromFirst 완료 {firstFinished}, FromRunning 안 보이는데 공격 {memoryHiddenAttack}, 보이는데 순찰 {memoryIgnored}");

        // 5. 무작위 간격
        var random = new Random(20261208);
        for (int round = 0; round < 20000; round++)
        {
            bool visible = false, flash = false;
            BtNode good = GuardTree.Mixed(() => visible, on => flash = on);
            var expected = new Reference();
            for (int t = 0; t < 300; t++)
            {
                if (random.Next(40) == 0) visible = !visible;
                float dt = 0.005f + (float)random.NextDouble() * 0.095f;
                good.Tick(dt); expected.Step(visible, dt);
                Check(NameOf(good) == expected.State && flash == (expected.State == "사격"), "무작위 간격 대조");
            }
        }

        // 6. 이미 도착했으면 Success인 이동은 FromFirst Sequence에서도 다음 행동을 막지 않는다
        var patrol = new Sequence("순찰", Resume.FromFirst, new MoveTo(), new TimedAction("둘러보기", 2f));
        var patrolTrace = new List<NodeStatus>();
        for (int t = 0; t < 5; t++) patrolTrace.Add(patrol.Tick(1f));
        Check(patrolTrace.Take(4).All(s => s == NodeStatus.Running) && patrolTrace[4] == NodeStatus.Success, "도착 검사 이동");

        // 7. 중단 순서: 새 행동의 시작이 먼저, 이전 행동의 정리가 나중
        var order = new List<string>();
        bool see = false;
        var tree = new Selector("s", Resume.FromFirst,
            new Sequence("a", Resume.FromFirst, new Condition("c", () => see), new TimedAction("new", 1f, () => order.Add("새 행동 시작"))),
            new TimedAction("old", 5f, null, () => order.Add("이전 행동 정리")));
        tree.Tick(1f); see = true; tree.Tick(1f);
        Check(string.Join(",", order) == "새 행동 시작,이전 행동 정리", "중단 순서");

        // 8. 잘못된 입력
        Throws<ArgumentException>(() => new Sequence("s", Resume.FromFirst), "빈 자식");
        Throws<ArgumentException>(() => new Sequence("s", Resume.FromFirst, (BtNode[])null), "null 배열");
        Throws<ArgumentException>(() => new Selector("s", Resume.FromFirst, new BtNode[] { null }), "null 자식");
        Throws<ArgumentNullException>(() => new Condition("c", null), "null 조건");
        foreach (float bad in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
            Throws<ArgumentOutOfRangeException>(() => new TimedAction("t", bad), "잘못된 시간");
        foreach (float bad in new[] { -1f, float.NaN, float.PositiveInfinity })
            Throws<ArgumentOutOfRangeException>(() => new TimedAction("t", 1f).Tick(bad), "잘못된 dt");

        string planPath = args.Length > 0 ? args[0] : Environment.GetEnvironmentVariable("BLOG_ANIMATION_PLAN");
        if (!string.IsNullOrEmpty(planPath)) AnimationPlan.Write(planPath, first, running, mixed);
        Console.WriteLine($"PASS: {assertions} assertions total");
    }
}
