# MainEscape Implementation Roadmap

Updated: 2026-08-13

## Goal

Ship a two-week demo built from three independent five-floor chapters:
Hospital, Pool, and Office. Hospital is the completed content baseline. The
remaining production work is the ten Pool/Office maps, their authored
objectives, lighting, encounters, and a final play/build pass.

## Completed Foundation

- Three chapter definitions and three 5F-to-1F route graphs
- Lobby selection for Hospital, Pool, and Office
- Ten Pool/Office scene scaffolds in Build Settings
- Direct-authored map hierarchy for tiles, visuals, blockers, and markers
- Scene quota-driven Patrol/Sentry/Stalker spawning
- Zero-quota and valid-vent-route spawn gates
- Hospital 5F vent-only policy
- Inspector-authored light switch using existing light exposure behavior
- Focused CLI scaffold, encounter, lobby, and EditMode checks

## Current Priority: One Playable Pool Slice

Start with `Assets/Scenes/Pool_5F.unity`.

1. Paint a reachable `PlayerStart -> member card -> exit` route.
2. Paint `BlockAll` and `MoveOnly` after the visible layout.
3. Place one patrol and verify investigate, chase, search, and recovery.
4. Add only the authored light switches needed by that route.
5. Verify retry and Pool 5F-to-4F transition.

This slice is the reusable map-production pattern. Do not add procedural map
generation, a second AI framework, swimming, water simulation, or a puzzle
framework.

## Remaining Map Order

1. Pool 5F vertical slice
2. Pool 4F, 3F, 2F, 1F
3. Office 5F vertical slice using the same floor contract
4. Office 4F, 3F, 2F, 1F
5. Three chapter runs, build, and release packaging

Floor concepts and enemy quotas are in
`Docs/design/BackroomsFifteenFloorMapAndEnemyDesign.md`. The practical placement
order is in `Docs/design/ManualMapAuthoringStart.md`.

## Release Gates

Per floor:

- player start, objective, and exit are reachable
- visible walls/doors agree with `BlockAll` and `MoveOnly`
- only the authored Patrol/Sentry/Stalker quota spawns
- chase returns through search without a stuck enemy
- retry reloads the same chapter floor

Per chapter:

- the lobby button starts the correct 5F
- each transition stays within its chapter through 1F
- 1F clear returns to the lobby

Before a release build, rerun the three CLI sentinels and focused EditMode
tests listed in `Docs/status/MainEscapeCurrentState.md`, then perform one manual
full run per chapter.

## Cut Order If Schedule Slips

Cut optional scares first, then a second enemy, then decorative prop variety.
Do not cut route reachability, the objective/exit loop, one proven enemy
behavior, retry, or chapter return.

## Deferred

- broad runtime refactors and renames
- procedural generation
- new enemy controller families
- migration of legacy `Resources/Floors/MainEscape` prefabs
- expansion of validators beyond the current release contracts
