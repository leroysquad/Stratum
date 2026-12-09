using System.Diagnostics;
using Vintagestory.Essentials;

// Vanilla bucket-array PathNodeSet (pre-#472) for apples-to-apples timing on the same harness.
internal sealed class LegacyPathNodeSet
{
    int arraySize = 16;
    PathNode[][] buckets = new PathNode[4][];
    int[] bucketCount = new int[4];
    int size;

    public int Count => size;

    public LegacyPathNodeSet()
    {
        for (int i = 0; i < 4; i++) buckets[i] = new PathNode[arraySize];
    }

    public void Clear()
    {
        for (int i = 0; i < 4; i++) bucketCount[i] = 0;
        size = 0;
    }

    public bool Add(PathNode value)
    {
        int bucket = (value.Z % 2) * 2 + (value.X % 2);
        bucket = (bucket + 4) % 4;
        PathNode[] set = buckets[bucket];
        int bucketSize = bucketCount[bucket];
        int i = bucketSize;
        while (--i >= 0)
        {
            if (value.Equals(set[i])) return false;
        }

        if (bucketSize >= arraySize)
        {
            ExpandArrays();
            set = buckets[bucket];
            bucketSize = bucketCount[bucket];
        }

        float fCost = value.fCost;
        for (i = bucketSize - 1; i >= 0; i--)
        {
            if (set[i].fCost < fCost) continue;
            if (set[i].fCost == fCost && set[i].hCost < value.hCost) continue;
            break;
        }

        i++;
        int j = bucketSize;
        while (j > i) set[j] = set[--j];
        set[i] = value;
        bucketCount[bucket] = bucketSize + 1;
        size++;
        return true;
    }

    public PathNode RemoveNearest()
    {
        if (size == 0) return null;
        PathNode nearestNode = null;
        int bucketToRemoveFrom = 0;

        for (int bucket = 0; bucket < 4; bucket++)
        {
            int endIndex = bucketCount[bucket] - 1;
            if (endIndex < 0) continue;
            PathNode node = buckets[bucket][endIndex];
            if (nearestNode is null || node.fCost < nearestNode.fCost || (node.fCost == nearestNode.fCost && node.hCost < nearestNode.hCost))
            {
                nearestNode = node;
                bucketToRemoveFrom = bucket;
            }
        }

        bucketCount[bucketToRemoveFrom]--;
        size--;
        return nearestNode;
    }

    public PathNode TryFindValue(PathNode value)
    {
        int bucket = (value.Z % 2) * 2 + (value.X % 2);
        bucket = (bucket + 4) % 4;
        PathNode[] set = buckets[bucket];
        int bucketSize = bucketCount[bucket];
        int i = bucketSize;
        while (--i >= 0)
        {
            if (value.Equals(set[i])) return set[i];
        }

        return null;
    }

    private void ExpandArrays()
    {
        int newSize = arraySize * 3 / 2;
        for (int bucket = 0; bucket < 4; bucket++)
        {
            PathNode[] newArray = new PathNode[newSize];
            int bucketSize = bucketCount[bucket];
            PathNode[] set = buckets[bucket];
            for (int i = 0; i < bucketSize; i++) newArray[i] = set[i];
            buckets[bucket] = newArray;
        }

        arraySize = newSize;
    }
}

internal static class Program
{
    private const int GridWidth = 64;
    private const int GridDepth = 64;
    private const int Iterations = 25;

    private static int Main()
    {
        long legacyAlloc = MeasureAllocated(RunLegacyPathNodeSet, out long legacyMs);
        long heapAlloc = MeasureAllocated(RunStratumPathNodeSet, out long heapMs);

        Console.WriteLine("PathNodeSet harness (64x64 grid inserts + extractions, x" + Iterations + "):");
        Console.WriteLine($"  legacy buckets: {legacyMs} ms, allocated bytes (delta): {legacyAlloc}");
        Console.WriteLine($"  indexed heap:   {heapMs} ms, allocated bytes (delta): {heapAlloc}");
        if (legacyMs > 0)
        {
            Console.WriteLine($"  wall-clock speedup: {legacyMs / (double)heapMs:F2}x");
        }

        return 0;
    }

    private static long MeasureAllocated(Action action, out long elapsedMs)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        long before = GC.GetAllocatedBytesForCurrentThread();
        Stopwatch sw = Stopwatch.StartNew();
        action();
        sw.Stop();
        long after = GC.GetAllocatedBytesForCurrentThread();
        elapsedMs = sw.ElapsedMilliseconds;
        return Math.Max(0, after - before);
    }

    private static void RunLegacyPathNodeSet()
    {
        LegacyPathNodeSet set = new LegacyPathNodeSet();
        PathNode probe = new PathNode(new Vintagestory.API.MathTools.BlockPos(0, 0, 0));
        for (int iter = 0; iter < Iterations; iter++)
        {
            set.Clear();
            SeedGrid(set.Add, probe);
            DrainOpenSet(set.RemoveNearest, set.Count);
        }
    }

    private static void RunStratumPathNodeSet()
    {
        PathNodeSet set = new PathNodeSet();
        PathNode probe = new PathNode(new Vintagestory.API.MathTools.BlockPos(0, 0, 0));
        for (int iter = 0; iter < Iterations; iter++)
        {
            set.Clear();
            SeedGrid(set.Add, probe);
            DrainOpenSet(set.RemoveNearest, set.Count);
        }
    }

    private static void SeedGrid(Func<PathNode, bool> add, PathNode probe)
    {
        for (int z = 0; z < GridDepth; z++)
        {
            for (int x = 0; x < GridWidth; x++)
            {
                probe.Set(x, 64, z);
                PathNode node = new PathNode(probe)
                {
                    gCost = x + z,
                    hCost = Math.Abs(x - 32) + Math.Abs(z - 32)
                };
                add(node);
            }
        }
    }

    private static void DrainOpenSet(Func<PathNode> removeNearest, int count)
    {
        for (int i = 0; i < count; i++)
        {
            PathNode removed = removeNearest();
            if (removed is null) break;
        }
    }
}