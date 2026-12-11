using System;

public static class Program
{
    public static void Main()
    {
        Run("모두 FromFirst", (see, log) => GuardTree.Uniform(Resume.FromFirst, see, log));
        Run("모두 FromRunning", (see, log) => GuardTree.Uniform(Resume.FromRunning, see, log));
        Run("섞어 쓰기", (see, log) => GuardTree.Mixed(see, log));
    }

    private static void Run(string title, Func<Func<bool>, Action<bool>, BtNode> build)
    {
        bool visible = false;
        string muzzle = "";
        BtNode tree = build(() => visible, on => muzzle += on ? " 화염 켬" : " 화염 끔");

        Console.WriteLine($"[{title}]");
        for (int tick = 1; tick <= 11; tick++)
        {
            visible = tick >= 4 && tick <= 6;   // 적은 4~6틱에만 보인다
            muzzle = "";
            NodeStatus status = tree.Tick(1f);  // 한 틱을 1초로 둔다
            string now = tree.RunningLeaf?.Name ?? "(없음)";
            Console.WriteLine($"{tick,2} {(visible ? "보임" : "----")} {status} {now}{muzzle}");
        }
    }
}
