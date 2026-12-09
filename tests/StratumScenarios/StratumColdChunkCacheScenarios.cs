using System;
using System.Diagnostics;
using System.Reflection;
using Atlas.XUnit;
using Vintagestory.API.MathTools;
using Xunit;

namespace StratumScenarios;

/// <summary>
/// Unit coverage for StratumServer/Stratum #318 cold-chunk cache and compress proximity policy.
/// </summary>
public class StratumColdChunkCacheScenarios
{
	private static Type RequireType(string typeName)
	{
		Type? type = Type.GetType(typeName + ", VintagestoryLib");
		Assert.True(type != null, typeName + " not found in VintagestoryLib.");
		return type!;
	}

	[Fact]
	public void ColdChunkCache_Should_EvictOldest_When_EntryBudgetExceeded()
	{
		Type cacheType = RequireType("Vintagestory.Server.StratumColdChunkCache");
		object cache = Activator.CreateInstance(cacheType, 64, 16L * 1024 * 1024)!;

		MethodInfo put = cacheType.GetMethod("Put")!;
		MethodInfo tryGet = cacheType.GetMethod("TryGet")!;
		byte[] payload = new byte[8];
		for (ulong i = 0; i < 65; i++)
		{
			put.Invoke(cache, new object[] { i, payload });
		}

		object[] missArgs = new object[] { 0UL, null! };
		Assert.False((bool)tryGet.Invoke(cache, missArgs)!);
		object[] hitArgs = new object[] { 64UL, null! };
		Assert.True((bool)tryGet.Invoke(cache, hitArgs)!);
	}

	[Fact]
	public void ChunkMemoryPolicy_OrBug_Would_Keep_ManyMoreChunksHot_Than_Chebyshev()
	{
		Type policyType = RequireType("Vintagestory.Server.StratumChunkMemoryPolicy");
		MethodInfo shouldKeep = policyType.GetMethod("ShouldKeepChunkUncompressed")!;
		Type chunkPosType = RequireType("Vintagestory.Common.Database.ChunkPos");
		object candidate = Activator.CreateInstance(chunkPosType, 10, 0, 10, 0)!;
		BlockPos player = new BlockPos(10, 0, 0, 0);

		bool legacyOrKeeps = Math.Abs(player.X - 10) < 2 || Math.Abs(player.Z - 10) < 2;
		bool chebyshevKeeps = (bool)shouldKeep.Invoke(null, new object[] { candidate, new[] { player }, 2 })!;

		int legacyCount = 0;
		int chebyshevCount = 0;
		for (int x = 0; x < 32; x++)
		{
			for (int z = 0; z < 32; z++)
			{
				object pos = Activator.CreateInstance(chunkPosType, x, 0, z, 0)!;
				if (Math.Abs(player.X - x) < 2 || Math.Abs(player.Z - z) < 2)
				{
					legacyCount++;
				}
				if ((bool)shouldKeep.Invoke(null, new object[] { pos, new[] { player }, 2 })!)
				{
					chebyshevCount++;
				}
			}
		}

		Assert.True(legacyOrKeeps);
		Assert.False(chebyshevKeeps);
		Assert.True(legacyCount > chebyshevCount * 3);
	}

	[Fact]
	public void ColdChunkCache_Microbenchmark_Should_Show_CheapHits()
	{
		Type cacheType = RequireType("Vintagestory.Server.StratumColdChunkCache");
		object cache = Activator.CreateInstance(cacheType, 4096, 32L * 1024 * 1024)!;
		MethodInfo put = cacheType.GetMethod("Put")!;
		MethodInfo tryGet = cacheType.GetMethod("TryGet")!;
		MethodInfo snapshot = cacheType.GetMethod("Snapshot")!;

		byte[] payload = new byte[4096];
		new Random(42).NextBytes(payload);
		for (ulong i = 0; i < 2000; i++)
		{
			put.Invoke(cache, new object[] { i, payload });
		}
		long beforeHeap = GC.GetTotalMemory(forceFullCollection: true);

		Stopwatch sw = Stopwatch.StartNew();
		int hits = 0;
		for (int round = 0; round < 50_000; round++)
		{
			object[] args = new object[] { (ulong)(round % 2000), null! };
			if ((bool)tryGet.Invoke(cache, args)!)
			{
				hits++;
			}
		}
		sw.Stop();

		long afterHeap = GC.GetTotalMemory(forceFullCollection: false);
		object snap = snapshot.Invoke(cache, null)!;
		long snapBytes = (long)snap.GetType().GetProperty("Bytes")!.GetValue(snap)!;

		Assert.Equal(50_000, hits);
		Assert.True(sw.ElapsedMilliseconds < 500, $"expected fast cache hits, took {sw.ElapsedMilliseconds}ms");
		Assert.True(snapBytes <= 32 * 1024 * 1024);
		Assert.True(afterHeap - beforeHeap < 8 * 1024 * 1024, "cache should not grow heap unboundedly during hits");
	}
}