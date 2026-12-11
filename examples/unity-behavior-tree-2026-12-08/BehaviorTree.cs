using System;

public enum NodeStatus { Success, Failure, Running }

// 다음 틱에 자식을 어디서부터 실행할지.
public enum Resume
{
    FromFirst,    // 매 틱 첫 자식부터 다시 확인한다
    FromRunning   // Running이던 자식부터 이어서 한다
}

public abstract class BtNode
{
    public string Name { get; }
    public bool IsRunning { get; private set; }   // 직전 틱 결과가 Running이었는가
    public virtual BtNode RunningLeaf => IsRunning ? this : null;   // 지금 실행 중인 말단 행동

    protected BtNode(string name) { Name = name; }

    public NodeStatus Tick(float dt)
    {
        if (!(dt >= 0f) || float.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
        NodeStatus status = OnTick(dt);
        IsRunning = status == NodeStatus.Running;
        return status;
    }

    // 끝나기 전에 다른 가지로 넘어갈 때 부모가 부른다. 실행 중이 아니면 아무 일도 없다.
    public void Abort()
    {
        if (!IsRunning) return;
        IsRunning = false;
        OnAbort();
    }

    protected abstract NodeStatus OnTick(float dt);
    protected virtual void OnAbort() { }
}

// Sequence와 Selector는 "어떤 결과일 때 다음 자식으로 넘어가는가"만 다르다.
public abstract class Composite : BtNode
{
    private readonly NodeStatus passOn;
    private readonly Resume resume;
    private readonly BtNode[] children;
    private int runningIndex = -1;

    public override BtNode RunningLeaf => IsRunning ? children[runningIndex].RunningLeaf : null;

    protected Composite(string name, NodeStatus passOn, Resume resume, BtNode[] children) : base(name)
    {
        if (children == null || children.Length == 0 || Array.IndexOf(children, null) >= 0)
            throw new ArgumentException("자식 노드가 필요합니다.", nameof(children));
        this.passOn = passOn;
        this.resume = resume;
        this.children = children;
    }

    protected override NodeStatus OnTick(float dt)
    {
        int previous = runningIndex;
        int start = resume == Resume.FromRunning && previous >= 0 ? previous : 0;
        for (int i = start; i < children.Length; i++)
        {
            NodeStatus status = children[i].Tick(dt);
            if (status == passOn) continue;

            // 여기서 멈춘다. 지난 틱에 실행 중이던 다른 자식이 남아 있으면 정리한다.
            if (previous >= 0 && previous != i) children[previous].Abort();
            runningIndex = status == NodeStatus.Running ? i : -1;
            return status;
        }
        runningIndex = -1;
        return passOn;
    }

    protected override void OnAbort()
    {
        children[runningIndex].Abort();
        runningIndex = -1;
    }
}

// 순서: 자식이 성공해야 다음으로 간다. 하나라도 실패하면 실패.
public sealed class Sequence : Composite
{
    public Sequence(string name, Resume resume, params BtNode[] children)
        : base(name, NodeStatus.Success, resume, children) { }
}

// 선택: 자식이 실패해야 다음으로 간다. 하나라도 성공하면 성공.
public sealed class Selector : Composite
{
    public Selector(string name, Resume resume, params BtNode[] children)
        : base(name, NodeStatus.Failure, resume, children) { }
}

public sealed class Condition : BtNode
{
    private readonly Func<bool> test;

    public Condition(string name, Func<bool> test) : base(name)
    {
        this.test = test ?? throw new ArgumentNullException(nameof(test));
    }

    protected override NodeStatus OnTick(float dt) => test() ? NodeStatus.Success : NodeStatus.Failure;
}

// 정해진 시간 동안 Running을 돌려주는 행동. 시작한 틱은 0초로 센다.
public sealed class TimedAction : BtNode
{
    private readonly float duration;
    private readonly Action onStart, onStop;
    public float Elapsed { get; private set; }

    // onStop은 끝까지 했을 때와 중단됐을 때 모두 한 번 불린다.
    public TimedAction(string name, float duration, Action onStart = null, Action onStop = null) : base(name)
    {
        if (!(duration > 0f) || float.IsInfinity(duration)) throw new ArgumentOutOfRangeException(nameof(duration));
        this.duration = duration;
        this.onStart = onStart;
        this.onStop = onStop;
    }

    protected override NodeStatus OnTick(float dt)
    {
        if (!IsRunning)
        {
            Elapsed = 0f;
            onStart?.Invoke();
            return NodeStatus.Running;
        }
        Elapsed += dt;
        if (Elapsed < duration) return NodeStatus.Running;
        onStop?.Invoke();
        return NodeStatus.Success;
    }

    protected override void OnAbort() => onStop?.Invoke();
}
