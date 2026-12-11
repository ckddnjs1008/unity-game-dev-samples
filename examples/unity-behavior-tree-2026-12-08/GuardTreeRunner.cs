using UnityEngine;

// 빈 GameObject에 붙이고 Play 모드에서 Enemy Visible을 켰다 끈다.
public sealed class GuardTreeRunner : MonoBehaviour
{
    [SerializeField] private bool enemyVisible;
    [SerializeField] private GameObject muzzleFlash;   // 비워 둬도 된다

    private BtNode tree;
    private string runningAction = "(없음)";

    private void Awake()
    {
        tree = GuardTree.Mixed(() => enemyVisible, SetMuzzle);
    }

    private void Update()
    {
        tree.Tick(Time.deltaTime);

        string now = tree.RunningLeaf?.Name ?? "(없음)";
        if (now == runningAction) return;
        Debug.Log($"{runningAction} -> {now}", this);
        runningAction = now;
    }

    // 컴포넌트가 꺼질 때 실행 중이던 행동과 로그 기준을 함께 정리한다.
    private void OnDisable()
    {
        tree?.Abort();
        runningAction = "(없음)";
    }

    private void SetMuzzle(bool on)
    {
        Debug.Log(on ? "총구 화염 켜기" : "총구 화염 끄기", this);
        if (muzzleFlash != null) muzzleFlash.SetActive(on);
    }
}
