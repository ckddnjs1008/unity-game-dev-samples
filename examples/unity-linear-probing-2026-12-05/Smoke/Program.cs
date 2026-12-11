using System;

public static class Program
{
    public static void Main()
    {
        foreach (bool tombstone in new[] { false, true })
        {
            var table = new LinearProbingTable(8, tombstone);
            table.Set(3, 100);   // [3]
            table.Set(11, 101);  // [3]이 차 있어 [4]
            table.Set(19, 102);  // [3], [4]가 차 있어 [5]
            table.Remove(11);
            bool found = table.TryGetValue(19, out int value);
            string mode = tombstone ? "tombstone" : "empty";
            Console.WriteLine($"{mode}: count={table.Count}, find 19 -> {(found ? value.ToString() : "not found")}");
        }
    }
}
