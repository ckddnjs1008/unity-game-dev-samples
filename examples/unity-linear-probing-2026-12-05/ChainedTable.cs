using System;
using System.Collections.Generic;

// 비교용 분리 연결법: 칸마다 목록을 두고, 같은 칸에 온 키는 그 목록에 붙인다.
// 이 예제는 버킷 수를 늘리지 않는다(목록이 길어지면 느려진다).
public sealed class ChainedTable
{
    private readonly List<KeyValuePair<int, int>>[] buckets;

    public ChainedTable(int bucketCount = 8)
    {
        if (bucketCount < 1) throw new ArgumentOutOfRangeException(nameof(bucketCount));
        buckets = new List<KeyValuePair<int, int>>[bucketCount];
        for (int i = 0; i < bucketCount; i++) buckets[i] = new List<KeyValuePair<int, int>>();
    }

    public int Count { get; private set; }

    private List<KeyValuePair<int, int>> BucketOf(int key) =>
        buckets[(int)(unchecked((uint)key) % (uint)buckets.Length)];

    public void Set(int key, int value)
    {
        var bucket = BucketOf(key);
        for (int i = 0; i < bucket.Count; i++)
        {
            if (bucket[i].Key == key) { bucket[i] = new KeyValuePair<int, int>(key, value); return; }
        }
        bucket.Add(new KeyValuePair<int, int>(key, value));
        Count++;
    }

    public bool TryGetValue(int key, out int value)
    {
        foreach (var pair in BucketOf(key))
        {
            if (pair.Key == key) { value = pair.Value; return true; }
        }
        value = 0;
        return false;
    }

    // 다른 키의 검색은 자기 목록 안에서만 일어나므로, 목록에서 빼기만 하면 된다.
    public bool Remove(int key)
    {
        var bucket = BucketOf(key);
        for (int i = 0; i < bucket.Count; i++)
        {
            if (bucket[i].Key == key) { bucket.RemoveAt(i); Count--; return true; }
        }
        return false;
    }
}
