using System;

// 같은 행동 네 개를 쓰고, 자식을 어디서부터 다시 실행하는지만 다른 경비병 트리.
public static class GuardTree
{
    // 모든 노드에 같은 방식을 쓴 트리. 두 값 모두 문제가 생긴다.
    public static BtNode Uniform(Resume resume, Func<bool> enemyVisible, Action<bool> muzzle = null)
    {
        return new Selector("경비병", resume,
            new Sequence("공격", resume,
                new Condition("적 보임?", enemyVisible),
                Aim(), Fire(muzzle)),
            new Sequence("순찰", resume, Move(), Look()));
    }

    // 조건을 다시 볼 곳은 FromFirst, 순서대로 끝낼 행동은 FromRunning.
    public static BtNode Mixed(Func<bool> enemyVisible, Action<bool> muzzle = null)
    {
        return new Selector("경비병", Resume.FromFirst,
            new Sequence("공격", Resume.FromFirst,
                new Condition("적 보임?", enemyVisible),
                new Sequence("조준 후 사격", Resume.FromRunning, Aim(), Fire(muzzle))),
            new Sequence("순찰", Resume.FromRunning, Move(), Look()));
    }

    private static BtNode Aim() => new TimedAction("조준", 1f);
    private static BtNode Fire(Action<bool> muzzle) =>
        new TimedAction("사격", 2f, () => muzzle?.Invoke(true), () => muzzle?.Invoke(false));
    private static BtNode Move() => new TimedAction("이동", 2f);
    private static BtNode Look() => new TimedAction("둘러보기", 2f);
}
