# Contributor roadmap (GAH fork)

Mirror of the living backlog in the project Agent Store (`docs/stratum-roadmap.md` on the Stratum performance Project). Targets upstream [StratumServer/Stratum](https://github.com/StratumServer/Stratum) `indev` via fork [leroysquad/Stratum](https://github.com/leroysquad/Stratum).

**Sync branch:** `cursor/sync-upstream-indev-921f`  
**Last updated:** 2025-12-09

## Active fork work

| Upstream issue | Branch / PR | Scope |
|----------------|-------------|--------|
| #430 ElementPose | `cursor/fix-430-element-pose-leak-921f` → [PR #1](https://github.com/leroysquad/Stratum/pull/1) | Animation cache / server reload |
| #471 / #472 Pathfinding | `cursor/pathfinding-471-472-dfc2` (pending PR) | `PathNode` pool, traversability cache, indexed `PathNodeSet` |

Do **not** open PRs or comments on `StratumServer/Stratum` for GAH fork experiments unless explicitly handing off a verified fix.

## Collision check (2025-12-09)

- Upstream #471, #472: **open issues, no open upstream PRs**
- Fork: no other open pathfinding PRs on `leroysquad/Stratum`
- Keep #318 chunk-memory work separate from pathfinding patches

## Verify locally

```bash
scripts/bootstrap.sh
dotnet build baseline/VintagestoryLib/VintagestoryLib.csproj -c Release
dotnet build VintageStory.slnx -c Release -p:EmbedPatchedFiles=true
dotnet run --project tests/PathfindingMicrobench -c Release
bash scripts/scenarios.sh --filter BootScenarios
```

**GAH Windows:** dotMemory + high-AI-count servers for allocation and path parity (not available in Linux CI VM).