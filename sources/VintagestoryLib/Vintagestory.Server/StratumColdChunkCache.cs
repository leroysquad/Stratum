using System;
using System.Collections.Generic;
using Vintagestory.API.MathTools;
using Vintagestory.Common.Database;

namespace Vintagestory.Server;

/// <summary>
/// Bounded LRU cache of serialized chunk payloads (same bytes as the <c>chunk</c> SQLite row).
/// Populated when dirty chunks are flushed on column unload; consulted before hitting the DB on reload.
/// Addresses StratumServer/Stratum #318 (cold-chunk retention without keeping full <see cref="Vintagestory.Common.ChunkData"/> live).
/// </summary>
internal sealed class StratumColdChunkCache
{
	private readonly int maxEntries;
	private readonly long maxBytes;
	private readonly object gate = new object();
	private readonly Dictionary<ulong, LinkedListNode<Entry>> index = new Dictionary<ulong, LinkedListNode<Entry>>();
	private readonly LinkedList<Entry> lru = new LinkedList<Entry>();

	private long totalBytes;
	private long hits;
	private long misses;

	public StratumColdChunkCache(int maxEntries, long maxBytes)
	{
		this.maxEntries = Math.Max(64, maxEntries);
		this.maxBytes = Math.Max(16 * 1024 * 1024, maxBytes);
	}

	public bool TryGet(ulong chunkIndex, out byte[] data)
	{
		lock (gate)
		{
			if (!index.TryGetValue(chunkIndex, out LinkedListNode<Entry> node))
			{
				misses++;
				data = null;
				return false;
			}
			lru.Remove(node);
			lru.AddFirst(node);
			hits++;
			data = node.Value.Data;
			return true;
		}
	}

	public void Put(ulong chunkIndex, byte[] data)
	{
		if (data == null || data.Length == 0)
		{
			return;
		}
		lock (gate)
		{
			if (index.TryGetValue(chunkIndex, out LinkedListNode<Entry> existing))
			{
				totalBytes -= existing.Value.Data.Length;
				lru.Remove(existing);
				index.Remove(chunkIndex);
			}
			LinkedListNode<Entry> node = new LinkedListNode<Entry>(new Entry(chunkIndex, data));
			lru.AddFirst(node);
			index[chunkIndex] = node;
			totalBytes += data.Length;
			EvictWhileOverBudget();
		}
	}

	public void Remove(ulong chunkIndex)
	{
		lock (gate)
		{
			if (!index.TryGetValue(chunkIndex, out LinkedListNode<Entry> node))
			{
				return;
			}
			totalBytes -= node.Value.Data.Length;
			lru.Remove(node);
			index.Remove(chunkIndex);
		}
	}

	public void Clear()
	{
		lock (gate)
		{
			index.Clear();
			lru.Clear();
			totalBytes = 0;
		}
	}

	public StratumColdChunkCacheSnapshot Snapshot()
	{
		lock (gate)
		{
			return new StratumColdChunkCacheSnapshot(index.Count, totalBytes, hits, misses);
		}
	}

	private void EvictWhileOverBudget()
	{
		while (index.Count > maxEntries || totalBytes > maxBytes)
		{
			LinkedListNode<Entry> tail = lru.Last;
			if (tail == null)
			{
				break;
			}
			totalBytes -= tail.Value.Data.Length;
			index.Remove(tail.Value.ChunkIndex);
			lru.RemoveLast();
		}
	}

	private sealed class Entry
	{
		public ulong ChunkIndex { get; }
		public byte[] Data { get; }

		public Entry(ulong chunkIndex, byte[] data)
		{
			ChunkIndex = chunkIndex;
			Data = data;
		}
	}
}

internal readonly struct StratumColdChunkCacheSnapshot
{
	public int Entries { get; }
	public long Bytes { get; }
	public long Hits { get; }
	public long Misses { get; }

	public StratumColdChunkCacheSnapshot(int entries, long bytes, long hits, long misses)
	{
		Entries = entries;
		Bytes = bytes;
		Hits = hits;
		Misses = misses;
	}
}

/// <summary>Hot/cold chunk packing policy helpers for #318.</summary>
internal static class StratumChunkMemoryPolicy
{
	/// <summary>
	/// Returns true when a chunk should stay in uncompressed (hot) form near players.
	/// Uses Chebyshev distance in chunk coordinates; vanilla used separate X/Z OR thresholds which
	/// kept vast stripe-shaped regions hot.
	/// </summary>
	public static bool ShouldKeepChunkUncompressed(ChunkPos chunkPos, IReadOnlyList<BlockPos> playerChunkPositions, int radiusChunks)
	{
		if (playerChunkPositions == null || playerChunkPositions.Count == 0 || radiusChunks <= 0)
		{
			return false;
		}
		if (chunkPos.Dimension != 0)
		{
			return false;
		}
		int radius = Math.Max(1, radiusChunks);
		foreach (BlockPos playerChunk in playerChunkPositions)
		{
			if (playerChunk.dimension != chunkPos.Dimension)
			{
				continue;
			}
			int dx = Math.Abs(playerChunk.X - chunkPos.X);
			int dz = Math.Abs(playerChunk.Z - chunkPos.Z);
			if (Math.Max(dx, dz) < radius)
			{
				return true;
			}
		}
		return false;
	}
}