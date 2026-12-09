# Stratum contributor roadmap (fork)

This file mirrors the living roadmap maintained in the Project store.

**Canonical copy:** project docs at `docs/stratum-roadmap.md` in the shared Agent Store (updated by cloud agents).

## Quick links

- Fork: [leroysquad/Stratum](https://github.com/leroysquad/Stratum)
- Upstream target: [StratumServer/Stratum](https://github.com/StratumServer/Stratum) branch `indev`
- **#429:** closed (ServerUdpQueue growth fixed upstream via position-coalesce work)
- **#430:** open (ElementPose leak) — see active fork PR from branch `cursor/fix-430-element-pose-leak-921f`

## Top backlog (perf)

1. #430 ElementPose / server animator reload leak
2. #318 Chunk memory / cold-chunk cache
3. #319 Worldgen hot paths
4. #325 Outbound packet pipeline
5. #314 Entity collision broad-phase

See the store roadmap for done/next/build notes and PR URLs.