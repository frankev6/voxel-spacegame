# 02 — Drywake coding conventions

**Binding on `main` under [ADR-0129](decisions/ADR-0129-drywake-main.md).** Use the [architecture](01-architecture.md) for module and writer boundaries. [ConventionsTests](../Assets/Game/Tests/EditMode/Project/ConventionsTests.cs) enforces the mechanical subset. Keep the tests strict. Resolve a conflict in the spec or an ADR before changing the contract.

## 1. Files, namespaces, names

- Work under `Assets/Game/<Module>`. Match the namespace to the assembly and subfolder, for example `Game.App.Drywake`. One public type per matching file. Prefer internal types for ground features. Keep partial files grouped by behaviour.
- Use `camelCase` for private fields, including serialized fields, and `PascalCase` for public members and constants. Avoid prefixes. Use units where a bare number could mean seconds, ticks, degrees or metres.
- Name components with nouns, enableable states with adjectives and buffers for one element. Avoid a redundant `Component` suffix. Reserve `System` for ECS systems. Use `Job`, `Request`, `Service`, `Definition`, `Blob`, `View` and `ViewModel` suffixes for those roles. Events describe facts in the past tense.
- Use category-prefixed lowercase `snake_case` for content IDs. Keep numeric definition and producer IDs stable. Preserve old values when extending a catalogue or versioned layout.

## 2. ECS rules

`GroundSession` explicitly registers the local world and steps its impulse applier. Keep that boundary small. The following rules apply to shared ECS work.

1. Use unmanaged components, buffers, blobs, jobs and events. Use `ContentHash` or indices for data, `UnityObjectRef<T>` for Unity references and fixed strings for debug names. Keep managed `ContentId`, arrays and classes outside. Set `[InternalBufferCapacity(0)]` on buffers typically over 128 bytes.
2. Prefer `ISystem` with `[BurstCompile]` on the type and lifecycle methods. Reserve `SystemBase` for declared managed bridges. Specify `[UpdateInGroup]` and required ordering per [§5](01-architecture.md#5-frame-pipeline-system-groups-and-ordering). Require `GameplayActive` or the narrower required singleton for gameplay.
3. Use enableable state for frequent toggles. Record fixed-step structural changes into `GameplayEndCommandBufferSystem`. Use the corresponding initialization or end-simulation buffer elsewhere. Reserve direct structural operations for explicit owners such as grid spawn and private world setup. Batch creates, additions and destroys.
4. Schedule `IJobEntity` or `IJobChunk` through the dependency chain. Use parallel scheduling for disjoint writes. Update cached handles and lookups each tick, mark read-only inputs and document the disjointness proof before disabling a parallel restriction. No undocumented completions, blocking queries or main-thread entity scans in hot systems.
5. Key a parallel command buffer by chunk index, never thread index. For state-changing parallel events use the shared `NativeStream` channels with ordered reads. Merge by grid, source, producer kind and sequence as specified. Reserve parallel queues with unspecified order for presentation or managed notifications.
6. Use `Allocator.Temp` within the operation, `TempJob` for at most four frames and `Persistent` with an explicit owner and release path. Chain disposal handles. Read blob data by reference. Keep retired shared colliders alive through their last physics reader. Synchronously dispose private ground blobs after the last query.
7. Use `PhysicsLayers` filters and mass-aware impulses. Post body pushes through the impulse channel. Leave pose, velocity, mass and collider writes to their declared writers.

## 3. Managed (MonoBehaviour / plain C#) rules

- Keep Unity lifecycle code thin. Put testable behaviour in ordinary classes. Pass dependencies through scene references or constructors. Avoid auto-created singletons, object searches, `SendMessage` and `Resources.Load`.
- Sample devices through [PlaygroundActions](../Assets/Game/Input/PlaygroundActions.cs). Latch edges, step at `SimTime.FixedTimestep` and consume an edge once. Keep held input available on later ticks. Use ticks for cooldowns. Do not write `Time.timeScale` or use render delta in gameplay.
- Use stable order and deterministic `RngStreams`, `StableHash` or specified coordinate hashes. Never use `System.Random`, `UnityEngine.Random`, random GUIDs, `GetHashCode` or collection enumeration order to decide simulation or persisted state.
- Avoid mutable static state. If unavoidable, reset it at `SubsystemRegistration` in the same file. Document justified process-lifetime exceptions for [StaticStateAuditTests](../Assets/Game/Tests/EditMode/Project/StaticStateAuditTests.cs). A readonly collection can still mutate.
- Pair subscriptions and unsubscriptions with the same lifetime. Use the owned `EventBus<T>` for shared managed events. Prefer `Awaitable` for asynchronous I/O. Reserve `async void` for Unity messages with exception handling.
- Keep steady-state updates allocation-free. Reuse buffers. Avoid hot-loop LINQ, closures, boxing and repeated string formatting. Version binary data, validate lengths and IDs, and use the shared persistence container and strict Newtonsoft settings for saved data. Never serialize a save with `JsonUtility`.

## 4. UI rules

Use UI Toolkit. The scene’s `UIDocument` hosts [PilotHud.uxml](../Assets/Game/App/Drywake/PilotHud.uxml) and [PilotHud.uss](../Assets/Game/App/Drywake/PilotHud.uss). Use reusable classes and theme variables for style, with runtime values for dynamic content and layout. Route actions through the player. Views display results and must never edit the world or query devices. Check focus loss, pause, menu input, pointer lock and narrow layouts.

## 5. Art and presentation rules (placeholder policy)

Follow the [Drywake visual direction](specs/SPEC-94-wasteland.md) and [native reference views](design/wasteland/playground/README.md). Use original procedural or owned work, SIL OFL 1.1 fonts and explicit owner approval for each AI-generated asset. Never reference placeholder paths or names in runtime code. Use scene references, definitions and theme assets. Geometry for collision, placement and clearance comes from simulation data. A change to visual detail must leave the drive repeatable.

## 6. Errors and logging

Use `GameLog` and a category in runtime code. Count or warn once for recurring faults. Reject bad versions and malformed assets at import or load. Report the reason for rejected player actions. Keep event handler failures isolated and logged. Stop an automated run on exceptions, timeout or stalled progress and preserve its log.

## 7. Tests

Use `Behaviour_Condition_ExpectedResult` names. Pair focused EditMode state assertions with PlayMode checks for scene lifetime. Use actual plans and fixed inputs for driving regressions. Record starting conditions, tick counts and outcomes. For player-facing changes include native evidence and disclose staged poses or camera work. Follow [05-testing](05-testing.md).

## 8. Comments and docs

Explain constraints and invariants. Public types get a one-line XML summary identifying the relevant spec section. Use a task ID for deferred code work, for example `TODO(WLD-017)`. Keep player instructions in the README and contributor procedures in these guides.

## 9. Git

Use the claimed task and branch from [04-workflow](04-workflow.md). Format commits as `<TASK-ID>: <imperative summary>`. Include matching `.meta` files and preserve GUIDs. Use Git LFS for tracked binary assets. Exclude generated builds, logs, caches, `Library`, `Temp`, `UserSettings` and `obj`. Publishing requires the owner’s authorization for that push.
