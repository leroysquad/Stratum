# Stratum contributor roadmap (fork)

Fork target: [StratumServer/Stratum](https://github.com/StratumServer/Stratum) `indev` via `leroysquad/Stratum`.

**Sync branch:** `cursor/sync-upstream-indev-921f`

## Active

| Issue | Fork PR | Notes |
|-------|---------|-------|
| #430 ElementPose leak | [PR #1](https://github.com/leroysquad/Stratum/pull/1) | In progress |
| #318 Chunk memory / cold cache | TBD | Chebyshev compress proximity + LRU cold-chunk bytes cache |

## Done recently

| Item | Notes |
|------|--------|
| #429 ServerUdpQueue | Closed upstream |
| Sync `cursor/sync-upstream-indev-921f` | Merges upstream `indev` into fork `main` |

## Linux VM verify

- `scripts/bootstrap.sh`
- `dotnet build VintageStory.slnx -c Release -p:EmbedPatchedFiles=true` (symlink `baseline` → `.baseline` if embed fails)
- `scripts/scenarios.sh --filter StratumColdChunkCacheScenarios`

## GAH Windows gaps

- dotMemory / long bot load tests for heap proof under real chunk churn
- Full smoke-test to `RunGame` (Linux VM stalls at `(starting)`)