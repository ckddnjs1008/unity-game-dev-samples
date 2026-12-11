using System;
using System.Collections.Generic;

// 우선순위(int)가 가장 작은 항목을 먼저 꺼내는 이진 최소 힙.
// 배열 i번 칸의 자식은 2i+1, 2i+2이고 부모는 (i-1)/2다.
public sealed class MinHeap<T>
{
    private struct Entry
    {
        public T Item;
        public int Priority;
    }

    private readonly List<Entry> heap = new List<Entry>();
    private readonly bool pickSmallerChild;

    // 테스트와 애니메이션 기록용: 두 칸을 맞바꿀 때마다 (a, b)를 알린다.
    internal Action<int, int> Swapped;

    // pickSmallerChild: false는 '왼쪽 자식부터 보고 바로 내려가는' 잘못된 SiftDown을
    // 재현하려고 둔 옵션이다. 실제로는 기본값 true를 쓴다.
    public MinHeap(bool pickSmallerChild = true)
    {
        this.pickSmallerChild = pickSmallerChild;
    }

    public int Count => heap.Count;

    internal int PriorityAt(int index) => heap[index].Priority;
    internal T ItemAt(int index) => heap[index].Item;

    public void Push(T item, int priority)
    {
        heap.Add(new Entry { Item = item, Priority = priority });
        SiftUp(heap.Count - 1);
    }

    public bool TryPeek(out T item, out int priority)
    {
        if (heap.Count == 0)
        {
            item = default;
            priority = 0;
            return false;
        }
        item = heap[0].Item;
        priority = heap[0].Priority;
        return true;
    }

    public bool TryPop(out T item, out int priority)
    {
        if (!TryPeek(out item, out priority)) return false;
        int last = heap.Count - 1;
        Swap(0, last);          // 맨 끝 항목을 루트로 올리고
        heap.RemoveAt(last);    // 원래 루트(최솟값)는 끝에서 뺀다.
        if (heap.Count > 1) SiftDown(0);
        return true;
    }

    // 새 항목이 부모보다 작으면 부모와 바꾸며 위로 올라간다.
    private void SiftUp(int i)
    {
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (heap[parent].Priority <= heap[i].Priority) break;
            Swap(i, parent);
            i = parent;
        }
    }

    // 루트에 올린 항목이 자식보다 크면 '더 작은 자식'과 바꾸며 내려간다.
    private void SiftDown(int i)
    {
        int n = heap.Count;
        while (true)
        {
            int left = 2 * i + 1;
            if (left >= n) break;
            int right = left + 1;
            int child = left;
            if (pickSmallerChild)
            {
                if (right < n && heap[right].Priority < heap[left].Priority) child = right;
            }
            else if (heap[left].Priority >= heap[i].Priority && right < n)
            {
                child = right; // 잘못된 방식: 왼쪽이 부모보다 작으면 오른쪽은 보지도 않는다.
            }
            if (heap[child].Priority >= heap[i].Priority) break;
            Swap(i, child);
            i = child;
        }
    }

    private void Swap(int a, int b)
    {
        if (a == b) return;
        (heap[a], heap[b]) = (heap[b], heap[a]);
        Swapped?.Invoke(a, b);
    }
}
