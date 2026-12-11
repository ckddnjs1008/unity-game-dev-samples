using System;

// Abort 호출 줄만 지운 BehaviorTreeNoAbort.cs로 섞어 쓴 트리를 실행한다. 적은 4~6틱과 9틱 이후에 보인다.
public static class Program
{
    public static void Main()
    {
        bool visible = false, flash = false;
        BtNode tree = GuardTree.Mixed(() => visible, on => flash = on);
        for (int tick = 1; tick <= 10; tick++)
        {
            visible = tick >= 4 && tick <= 6 || tick >= 9;
            NodeStatus status = tree.Tick(1f);
            Console.WriteLine($"{tick,2} {(visible ? "보임" : "----")} {status} {tree.RunningLeaf?.Name ?? "(없음)"} 화염={(flash ? "켜짐" : "꺼짐")}");
        }
    }
}
