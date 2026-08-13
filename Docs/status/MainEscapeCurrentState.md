# MainEscape Current State

Snapshot date: 2026-08-13

This is the handoff source of truth for the current playable-content pass.
Read it before changing chapter routing, authored floors, encounters, or the
new Pool/Office maps.

## Release Shape

The game now has three independently selectable five-floor chapters. Each
chapter starts at 5F, clears down to 1F, then returns to the lobby.

- Hospital: `RMainScene_5F -> RMainScene_1F` (existing authored content)
- Pool: `Pool_5F -> Pool_1F` (five map-authoring scaffolds)
- Office: `Office_5F -> Office_1F` (five map-authoring scaffolds)

The lobby has explicit Hospital, Pool, and Office chapter buttons. Hospital
remains the default/recovery chapter; each button starts its referenced
`ChapterDefinition` through `RRunSessionController`.

## Build Settings

- `0`: `RMainEscape_Lobby`
- `1`: `RMainEscape_tuto` (support scene)
- `2-6`: `RMainScene_5F` through `RMainScene_1F`
- `7`: `RMainEscape_ElevatorTransition` (support scene)
- `8-12`: `Pool_5F` through `Pool_1F`
- `13-17`: `Office_5F` through `Office_1F`

Floor routing authority is
`ChapterDefinition -> RouteGraphDefinition -> RRunSessionController`.
`EditorBuildSettings` must remain aligned. Support scenes stay outside chapter
floor-node lists.

## Implemented In This Pass

- Added Pool and Office chapter/route assets and ten scene scaffolds.
- Registered all ten new floor scenes in Build Settings.
- Added lobby chapter selection without replacing the existing session/router
  flow.
- Moved encounter counts to the scene-authored floor quota. A zero patrol or
  chaser quota now means zero; it no longer triggers a fallback spawn.
- Vent spawning now requires a valid authored vent route. Hospital 5F alone is
  authored as vent-only; Pool and Office use ground encounters.
- Added `RAuthoredLightSwitchInteractable`. Place it directly in a scene and
  connect the controlled light GameObjects to `linkedLightObjects` in the
  Inspector.
- Replaced the retired oversized validation path for this pass with small,
  read-only chapter-scaffold and encounter-policy checks.

## CLI Verification Snapshot

The 2026-08-13 CLI pass completed with:

- `MAIN_ESCAPE_CHAPTER_SCAFFOLD_VALIDATION_PASS chapters=2 routes=2 scenes=10`
- `MAIN_ESCAPE_15F_ENCOUNTER_POLICY_VALIDATE_PASS scenes=15`
- `R_LOBBY_CHAPTER_BUTTONS_PASS`
- `REncounterPolicyEditModeTests`: 4 passed
- `RAuthoredLightSwitchInteractableEditModeTests`: 2 passed
- `RChapterStartButtonEditModeTests`: 1 passed
- Unity script compilation: passed

These checks prove scene/route structure, serialized encounter policy, lobby
wiring, and focused component behavior. They do not prove that the empty
Pool/Office maps are playable.

## Current Handoff Point

The next manual task is `Assets/Scenes/Pool_5F.unity`.

Author in this order: `Tiles_ground`, `Tiles_wall`, `Doors`,
`BlockAll`/`MoveOnly`,
`PlayerStart`, objective/key, exit, then one patrol route. Complete one playable
Pool 5F slice before copying layout patterns to the remaining nine scaffolds.
See `Docs/design/ManualMapAuthoringStart.md`.

## Ownership And Legacy Rules

- Direct scene/prefab placement and explicit Inspector references remain the
  normal authoring path.
- `MainEscapeFloorAuthoring` owns each floor's markers and encounter quota.
- `RFloorDirector` resolves authored data; `REncounterSpawner` only executes it.
- `Assets/Resources/Floors/MainEscape/*.prefab` remains legacy/migration data,
  not the source for new maps.
- Historical ADRs and audits describe earlier decisions; do not delete them
  when the current status changes.

## Next Reads

- `Docs/design/ManualMapAuthoringStart.md`
- `Docs/design/BackroomsFifteenFloorMapAndEnemyDesign.md`
- `Docs/design/FifteenFloorReleasePlan.md`
- `Docs/MainEscapeAuthoringGuide.md`
- `Docs/reference/PublicTopDownStealthGameReferences.md`
