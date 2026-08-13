# Fifteen-Floor Release Plan

## Release Shape

The release contains three independently selectable five-floor chapters. Each
chapter returns to the lobby after its 1F clear. This preserves the current
local `5F -> 1F` runtime contract and avoids a 15-floor route rewrite.

```text
Lobby
|- Hospital: RMainScene_5F -> RMainScene_1F
|- Pool: Pool_5F -> Pool_1F
`- Office: Office_5F -> Office_1F
```

`RRunRoutingSettings.DefaultChapter` remains Hospital for legacy direct-play
and recovery behavior. Lobby chapter buttons explicitly call
`RRunSessionController.StartChapterAndLoadGameplay(ChapterDefinition)`.

## Shared Floor Contract

Every new scene uses the new-chapter authoring menu and retains this authored
surface:

```text
RAuthoring/EditableFloor
|- Ground, Walls, Doors
|- GameplayOverlay/BlockAll, MoveOnly
|- Visual/Tiles, Props, Lights
|- InteractiveProps
`- AuthoringMarkers
   |- PlayerStart
   |- KeyPlacementMarkers
   |- ItemPlacementMarkers
   |- EnemyPlacementMarkers
   |- ChaserPlacementMarkers
   `- ScareMarkers
```

Each floor has one objective item, one exit, six to nine room modules, and at
most two enemies. A floor may add one existing-system rule; it may not add a
new runtime mechanic, enemy controller, puzzle framework, or procedural map
generator.

## Pool Chapter

| Floor | Objective | Distinct rule | Existing systems |
| --- | --- | --- | --- |
| 5F | Member card | Correct changing-room key path | Key, door, patrol |
| 4F | Stairs key | Wet tiles make loud noise | Noise floor, patrol |
| 3F | Office key | Long sightlines through glass | Fog, vision, sentry |
| 2F | Emergency key | Battery choice in darkness | Flashlight, battery, sentry |
| 1F | Exit card | Card then short escape chase | Chaser |

The pool is represented by wet surfaces, reflections, signs, and shower audio.
It does not include swimming, diving, water level, oxygen, valves, or pool AI.

## Office Chapter

| Floor | Objective | Distinct rule | Existing systems |
| --- | --- | --- | --- |
| 5F | Visitor badge | Cubicle sightline routing | Fog, patrol |
| 4F | Archive card | Key and locked-record-room route | Key, door, sentry |
| 3F | Meeting card | Noisy copier shortcut | Noise floor, patrol |
| 2F | Server access card | Battery detour choice | Flashlight, battery, sentry |
| 1F | Elevator card | Delayed stalker escape | Chaser |

Use eight reusable room modules: straight corridor, corner, T-junction,
elevator lobby, cubicle room, meeting room, archive room, and utility room.
Props remain visual by default. Only deliberate `BlockAll` or `MoveOnly` cells
control pathing and visibility.

## Canonical Runtime

- Routing: `ChapterDefinition -> RouteGraphDefinition -> RRunSessionController`
- Scene composition: `RSceneCompositionRoot -> RFloorDirector`
- Encounters: `REncounterSpawner -> EnemyRuntimeFactory -> EnemyStateMachine`
- Shared AI profiles: Patrol, Sentry, Chaser
- Scares: one authored `MainEscapeShadowStartleMarker` maximum per floor;
  never during loading, interaction, active pursuit, capture, or UI.

Ground AI and vent AI remain separate. Pool and Office use ground AI only.
The 5F vent-only rule must test for an authored valid vent route, not only
`FloorNumber == 5`, so non-hospital 5F scenes can spawn ground encounters.

## Release Gates

Per floor:

1. Player start -> objective -> exit is reachable.
2. Walls, doors, `BlockAll`, and `MoveOnly` agree with sight and movement.
3. Assigned enemy completes patrol/observe -> investigate -> chase -> search.
4. Failure retries the current floor; clear routes to the next chapter floor.
5. One authored scare is one-shot and non-blocking.

Per chapter:

1. Lobby button starts its correct `ChapterDefinition`.
2. 5F -> 1F route resolves only within that chapter.
3. 1F clear returns to lobby with result text.

## Two-Week Cut Line

Days 1-2: MCP connection, route assets, scene contract, and Pool 4F wet-noise
vertical slice.

Days 3-6: Remaining Pool floors and chapter route.

Days 7-10: Office 5F and remaining Office floors using the same room modules.

Days 11-12: Lobby chapter selection, route/encounter regression, audio and
light readability.

Days 13-14: Full chapter passes, build, and release packaging.

If schedule slips, cut optional scares first, then a second enemy. Do not cut
the reachable path, one enemy behavior proof, retry, or chapter return.
