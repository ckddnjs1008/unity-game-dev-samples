using System;

public enum SlotState : byte { Empty, Occupied, Deleted }

// 정수 키 -> 정수 값. 배열 한 줄에 직접 저장하고(열린 주소법),
// 칸이 차 있으면 바로 다음 칸을 본다(선형 탐사).
public sealed class LinearProbingTable
{
    private SlotState[] states;
    private int[] keys;
    private int[] values;
    private readonly bool useTombstone;
    private int count;    // 살아 있는 키 수
    private int deleted;  // 삭제 표시가 남은 칸 수

    // useTombstone = false는 버그 재현용이다. 실제로는 항상 true로 쓴다.
    public LinearProbingTable(int capacity = 8, bool useTombstone = true)
    {
        if (capacity < 2) throw new ArgumentOutOfRangeException(nameof(capacity));
        this.useTombstone = useTombstone;
        Allocate(capacity);
    }

    public int Count => count;
    public int Capacity => keys.Length;
    public int DeletedSlots => deleted;
    public int LastProbeCount { get; private set; }  // 직전 연산이 확인한 칸 수
    public SlotState StateAt(int slot) => states[slot];
    public int KeyAt(int slot) => keys[slot];

    // 키가 처음 가 볼 칸. C#의 %는 왼쪽 피연산자의 부호를 따르므로
    // key % Capacity는 음수 키에서 음수 인덱스가 된다. uint로 바꿔 0 이상으로 만든다.
    // unchecked: 오버플로 검사(checked)를 켠 빌드에서도 음수 키 변환이 예외 없이 동작한다.
    public int HomeSlot(int key) => (int)(unchecked((uint)key) % (uint)keys.Length);

    // 키가 있는 칸 번호, 없으면 -1.
    public int IndexOf(int key)
    {
        int i = HomeSlot(key);
        for (int n = 1; n <= keys.Length; n++)
        {
            LastProbeCount = n;
            if (states[i] == SlotState.Empty) return -1;  // 빈 칸: 이 뒤에는 이 키가 없다
            if (states[i] == SlotState.Occupied && keys[i] == key) return i;
            i = (i + 1) % keys.Length;                    // 다른 키나 삭제 표시: 다음 칸
        }
        return -1;
    }

    public bool TryGetValue(int key, out int value)
    {
        int i = IndexOf(key);
        value = i >= 0 ? values[i] : 0;
        return i >= 0;
    }

    // 값을 넣거나 덮어쓰고, 저장한 칸 번호를 돌려준다.
    public int Set(int key, int value)
    {
        // 이미 있는 키는 재구성 검사보다 먼저 찾아 그 자리에서 값만 바꾼다.
        int i = FindSlot(key, out bool exists);
        if (exists)
        {
            values[i] = value;
            return i;
        }

        // 새 키일 때만 적재율을 본다. 삭제 표시도 탐사 길이를 늘리므로 살아 있는 키와 함께 센다.
        if ((count + deleted + 1) * 4 > keys.Length * 3)
        {
            Rebuild();
            i = FindSlot(key, out _);
        }

        if (states[i] == SlotState.Deleted) deleted--;
        states[i] = SlotState.Occupied;
        keys[i] = key;
        values[i] = value;
        count++;
        return i;
    }

    // 키가 있으면 그 칸(exists = true), 없으면 새 키를 넣을 칸을 돌려준다.
    // 빈 칸까지 가서 키가 없다고 확인한 뒤에야 앞쪽 삭제 표시 칸을 고른다.
    private int FindSlot(int key, out bool exists)
    {
        int i = HomeSlot(key);
        int firstDeleted = -1;
        for (int n = 1; n <= keys.Length; n++)
        {
            LastProbeCount = n;
            if (states[i] == SlotState.Empty)
            {
                exists = false;
                return firstDeleted >= 0 ? firstDeleted : i;
            }
            if (states[i] == SlotState.Occupied && keys[i] == key)
            {
                exists = true;
                return i;
            }
            if (states[i] == SlotState.Deleted && firstDeleted < 0) firstDeleted = i;
            i = (i + 1) % keys.Length;
        }
        exists = false;
        if (firstDeleted >= 0) return firstDeleted;
        throw new InvalidOperationException("빈 칸이 없습니다.");  // 적재율 관리 덕분에 도달하지 않는다
    }

    public bool Remove(int key)
    {
        int i = IndexOf(key);
        if (i < 0) return false;
        count--;
        if (useTombstone)
        {
            states[i] = SlotState.Deleted;  // "여기 뭔가 있었다": 탐사는 계속 지나간다
            deleted++;
        }
        else
        {
            states[i] = SlotState.Empty;    // 버그: 뒤로 밀려난 키의 탐사 경로가 끊긴다
        }
        return true;
    }

    // 살아 있는 키만 새 배열에 다시 넣는다. 삭제 표시는 여기서 사라진다.
    // count + 1 > 기존 칸 수 / 2 이면 칸 수를 두 배로, 아니면 같은 크기로 다시 만든다.
    private void Rebuild()
    {
        SlotState[] oldStates = states;
        int[] oldKeys = keys, oldValues = values;
        int capacity = (count + 1) * 2 > oldKeys.Length ? oldKeys.Length * 2 : oldKeys.Length;
        Allocate(capacity);
        for (int i = 0; i < oldKeys.Length; i++)
            if (oldStates[i] == SlotState.Occupied) Set(oldKeys[i], oldValues[i]);
    }

    private void Allocate(int capacity)
    {
        states = new SlotState[capacity];
        keys = new int[capacity];
        values = new int[capacity];
        count = 0;
        deleted = 0;
    }
}
