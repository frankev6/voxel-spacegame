# SPEC-96 — Two Divers in one valley

| | |
|---|---|
| **Status** | Draft under WLD-023. The accepted MVP runs solo. |
| **Area code** | DUO |
| **Module(s)** | `Game.App` in `Assets/Game/App/Drywake/`, `Game.Net`, existing input and shared engine consumers |
| **Depends on specs** | [SPEC-94](SPEC-94-wasteland.md) for the playable valley, [SPEC-90](SPEC-90-coop-prototype.md) for retained transport, [SPEC-95](SPEC-95-vehicle-construction.md) for construction |
| **Depended on by** | SPEC-25 for fitting a friend's pack. SPEC-97 and SPEC-06 may extend the shared world. |
| **Milestone** | M4 |

> Start with the [handoff](../HANDOFF.md), [architecture](../01-architecture.md), [conventions](../02-conventions.md) and [glossary](../03-glossary.md). [ADR-0128](../decisions/ADR-0128-drywake-composition.md) and [ADR-0129](../decisions/ADR-0129-drywake-main.md) remain binding. DUO-001 needs an accepted decision before changing a role, writer, public API, package, dependency or wire format. The designs below are proposals.

## 1. Purpose

A friend joins while you are fixing a truck. They finish the rail, jet onto the moving deck, jump across to a bike and cut a return route through the stone. You can take that opening on the way home even if they disconnect. Each player can point to who is driving, what broke and where a rejected part went.

## 2. Scope

Deliver a private **Playground** on Apple Silicon macOS and Windows x64. Either machine can host one guest. Friends can explore separately, ride together, recover, build and paint. Each Diver controls at most one ride. Preserve ordinary solo launch, offline play, local pause and the existing reset warning.

- Use free workshop stock and the session repair plan. Keep meeting up, moving transfers and shared construction playable before adding a job, reward or inventory.
- SPEC-95 supplies the chassis and fitting rules. SPEC-25 adds consent and load rules for the two rear and two top pack faces. SPEC-97 supplies physical stock. SPEC-06 owns **Expedition** saves. Test those handoffs again when each consumer lands.
- Leave public matching to the appendix. Exclude dedicated servers, host migration, remote vehicle orders, fleet management, split screen, voice and competitive play.

## 3. Decisions and migration

1. **One authoritative tick.** Solo and Host use the same 60 Hz decisions and writers. Guest sends intent and presents confirmed state with limited local prediction. Repeatability applies to a recorded authority run on the same machine and build. Two platforms can produce different floating point trajectories.
2. **One scene.** [DrywakePlayer](../../Assets/Game/App/Drywake/DrywakePlayer.cs) builds one valley. [GroundSession](../../Assets/Game/App/Drywake/GroundSession.cs) currently creates a private Solo world and explicitly installs the impulse machinery. Add role selection at a tick boundary under the new ADR. Leave automatic bootstrap disabled. Run no transport, discovery, remote buffers or replication capture in Solo.
3. **Keep the transport boundary.** [NetTransport](../../Assets/Game/Net/Transport/NetTransport.cs) owns Unity Transport, framing, reliable fragments, unreliable packets and peer lifetime. Reuse it behind a ground session adapter with versioned negotiation. [NetProtocol](../../Assets/Game/Net/Protocol/NetProtocol.cs) currently identifies version 9 and allows four players. Enforce a separate two-player ground limit. Refuse the old protocol before loading state. Preserve legacy fixtures and message meanings. Keep `CoopNet`, ship commands, `OwnShipPredictor` and the space world groups out of ground boot.
4. **Keep decisions with their owners.** Follow [ADR-0117](../decisions/ADR-0117-coop-one-code-path.md). Net translates records. App routes them to the appropriate writer in §4. Preserve shared exact cell application and [NetWriterRulesTests](../../Assets/Game/Tests/EditMode/Net/NetWriterRulesTests.cs). Ground `VoxelBank` masks and `MotorPool` fittings need their own exact state readers. A ship grid snapshot cannot reconstruct a session repair plan.
5. **Remove the single-actor assumptions first.** [DriveDiver](../../Assets/Game/App/Drywake/DriveDiver.cs) currently constructs actor 1 and rejects other actors in `TryBoard`. Extract one actor record, route every existing solo call through it, compare the baseline, then exercise two input streams offline. Audit every read of `Sim.Diver`, `Active`, `Last`, `Seat` and `Driver` including workshop obstruction, camera, HUD, sound, encounter, enamel and journey checks.

## 4. Data model

Internal App records. DUO-001 defines field widths, caps and codecs. Keep existing stable types. A slot, object reference, array index or display name cannot identify a world object.

| Record | Contents | Sole owner |
|---|---|---|
| Session | WorldId, fresh session epoch, role, authoritative tick, rules and content hashes, connection generation, bound ActorId, readiness, last result and resume expiry | App session coordinator. Net owns peer queues. |
| Actor | Stable ActorId using PersistentId, previous and current pose, velocities, look, locomotion, grace and jump timers, fuel, support reference and local anchor, last safe point, occupied seat, last ride, last transfer tick, control generation | DriveSimulation. Derive occupant lookup and driver from the same record. |
| Ride | PersistentId, design, live and planned fittings, revision, enamel, fitting IDs, HP, turn, wear, motion, suspension, powered state, parking, contact and cooldown state | MotorPool owns fitting and plan changes. DriveSimulation owns motion through GroundSession. |
| Surface | Bank or grid ID, cell scale, signed brick coordinate, revision, masks, material changes, support and anchor changes, exposed boundaries | Badlands and its banks. DeckSurface samples captured moving supports. |
| Detached body | Pool slot and spawn tick, source grid and removed cells, pose, angular and linear velocities, retirement tick, collision status | Ground chunk owner. Retire the exact generation once. |
| Shared outing | Crossing phase and damage, opened paths, intake, discovered enamels, encounter identity, caller and live state, cycle phase and transition ticks | Respective world owners. Per-player hints, lens, menus and audio mix stay local. |

### 4.1 Commands and receipts

Use two streams. A motion sample carries epoch, actor, connection generation, control generation, intended host tick, motion sequence, labelled axes, held buttons and bounded look direction. Repeat up to eight recent samples over the unreliable channel. Consume at most one per actor and tick. Discard obsolete and duplicate samples. Hold the last levels for at most six missing ticks, then neutralize. Increment control generation and clear levels on disconnect, reported focus loss or transfer. Latch input across zero-tick frames. A discrete edge survives a lost packet on the reliable ordered stream.

| Reliable field | Meaning |
|---|---|
| Key | `(session epoch, ActorId, sequence)`. Allocate a nonzero increasing 64-bit sequence per actor, starting at 1. Include local host actions. |
| Immutable body | Intended host tick, action, control generation, target identity, payload and a sorted unique list of expected target IDs and revisions. Include fitting instance, local cell and rotation where applicable. |
| Receipt | Key, accepted or reason, resolved tick, authoritative commit number and resulting IDs and revisions. Send after the outcome is durable in the session journal. |

Bind actor and epoch to the accepted peer. Check the connection generation separately so a resumed peer can query its prior results. Parse the whole body before enqueueing. Require all revisions implied by the operation. Reject unknown actions, invalid lengths, non-finite values, extra targets and impossible rotations. Reconstruct the origin from the actor. Never accept a guest transform or computed hit.

Track contiguous sequences per actor. Buffer up to 32 ahead of a gap and request the missing sequence. Resync on overflow. Never execute past a gap. Assign the next open host tick when an intended tick has passed by at most 12 ticks. Reject older edges and leads over 12 ticks with a recorded reason. Keep admitted ticks nondecreasing for that actor. Resolve once in §5 order. Cache the last 256 terminal receipts with canonical request bytes, including rejections. An exact duplicate returns the same receipt or waits for the pending decision. Different bytes under a retained key constitute a protocol fault. A sequence below the retained window returns expired and forces state refresh. Keep the high-water mark for the epoch. Stop before counter wrap. New input after conflict requires a fresh preview, fresh revisions and a new key.

## 5. Systems, services and flow

```mermaid
flowchart LR
    A[Local actions] --> C[Host tick queue]
    B[Guest actions] --> N[Net transport]
    N --> C
    C --> D[Ground owners]
    D --> E[Committed state and receipts]
    E --> F[Host view]
    E --> G[Replica readers]
    G --> H[Guest view]
```

### 5.1 Starting and joining

**Esc → Play together → Host private** keeps the current Playground. Warn that the valley keeps moving. Bind only to the selected local interface. Show a copyable invitation, expiry, revoke and cancel. Default to trusted LAN or loopback. An opt-in **Find nearby** lists only temporarily visible sessions with compatible mode, availability and build. Advertise a short opaque label without credentials, player names or world details. Stop on expiry, hide, admission or closure. Discovery never grants admission.

**Join private** accepts a pasted invite. Show the destination and warn before abandoning any local session. Preserve the local world until handover succeeds. The invitation carries an endpoint, session reference and one-use random secret expiring after five minutes. Use an authenticated transport design reviewed in DUO-001. Generate secrets outside simulation. Require host confirmation of the pending join. Revoke on use, replacement or closure. Never log secrets, include them in discovery or retain them in saves. Provide explicit errors for unreachable host, occupied slot, incompatible build, declined or expired invitation and cancellation. Return to the prior game on failure.

1. Compare protocol, compatible build identifier, rules, mode, generator, catalogue and `Art.bytes` hashes. Platform binaries have separate checksums. Reject any mismatch before creating a Diver. Bind a fresh actor reservation and issue a separate resume credential.
2. At committed tick T capture an immutable baseline with world seed and changed regions, actors, rides, plans, supports, chunks, shared outing and clock. Number and bound the fragments. Include total decoded size, canonical hash and journal position. Continue stepping the host and retain changes from T + 1.
3. Stage verified data privately. Apply contiguous commits to an announced barrier, resolve references and rebuild queries. Acknowledge the resulting hash. On journal overrun restart once at a new T, then fail cleanly. Show progress and cancel. No controls before admission.
4. On the next host tick choose a clear supported point at the Switchyard, excluding both bodies and swept vehicle paths. Recheck clearance after edits. If none exists, return a blocked arrival and release the reservation. Publish admission once. Guest enables play after applying that record. A late join cannot replay earlier rewards, sounds or impacts.

### 5.2 One host tick

1. Pump Net outside the solver. Freeze eligible inputs at the tick boundary. Apply disconnect and permission changes first. Group by phase below, then ascending ActorId and sequence within each phase. Estimate host tick from snapshots and half the measured round trip. Record assigned ticks, admitted order, neutral samples and decisions for replay. Never wait for a peer.
2. Apply pending workshop operations once before stepping the valley, matching [Workshop](../../Assets/Game/App/Drywake/Workshop.cs). Validate against the current state after every earlier action. Begin the simulation tick, advance moving works and save previous poses.
3. Resolve recovery then seat interactions. Limit each actor to one voluntary transfer per tick. Capture deck poses, wake affected bodies, sample fittings, integrate every awake ride once in stable ID order and resolve pair contacts once. Only a continuing driver supplies levels.
4. Commit via `GroundSession.Commit` once. Advance the optional patrol once. Resolve seat loss before following seats or moving free Divers. Use each actor's support and charge. Avoid overlapping exits by reserving successful clearances through the tick.
5. Finish cuts, paint, exploration and chunk updates in [Valley](../../Assets/Game/App/Drywake/Valley.cs). Split the current valley cut cooldown per actor. Evaluate shared changes once and hints per actor. Revalidate affected supports before the next probe. Publish a numbered atomic commit and receipts after all owners finish. Consume edges once even across six catch-up ticks.

Use the existing private world setup and disposal. Keep shared structural changes in their designated command buffer and complete readers before retiring private shapes. Do not schedule a second ECS solve.

### 5.3 Two bodies and one ride

- Pick the targeted vehicle and seat first. Only on an empty vehicle, promote a passenger target to the closest clear driver within 2.25 m of the target and 4.3 m of the eyes. Retain the targeted seat on occupied rides or if the driver is occluded or distant. Show the resolved role before F. Include both seats and the occupancy generation. Recheck the promotion on the authoritative tick. If another player boards or the aperture closes, reject the stale result and refresh the prompt. Never redirect a losing claim to a different seat.
- **F** requests an explicit board or exit against the sampled seat and control generation. Recheck the 4.3 m reach, eye line, window, clearance, grid revision, fitting identity and vacancy. For simultaneous claims compare the same starting vacancy, reserve in actor order and reject the loser visibly. A seat vacated this tick becomes available next tick. A second driver fitting cannot grant a second steering channel. A passenger can look, change view with **V** and exit.
- On exit try the preferred side, opposite side and roof. Check both Divers, tyre sweep and overhead room. Stay seated on voluntary failure. Apply velocity at the actual socket, including angular velocity about the mass centre, then the normal eject impulse. Preserve coasting and the existing stopped-driver parking test. A passenger exit cannot park the ride.
- During seat destruction preserve the last valid socket and body motion. Follow an explicit surviving seat remap on a split only if it still has valid occupancy and clearance. Otherwise eject once, falling back to a validated safe point and then home. Keep the actor out of collision until safe placement succeeds. Never silently assign a replacement seat.
- A standing Diver retains support ID, revision and contact in carrier space. Sweep between consecutive carrier poses, add walking relative to the deck and reacquire the actual surface. Inherit point velocity once on jump, edge departure or support loss. Preserve pack fuel and grounded grace. Apply each supported contact reaction through the existing owner once. Compare standing still, walking against a turn and landing on the street at Last Crossing.
- **G** acts on this actor's active or last ride. Reject recovery when another Diver occupies or stands on it, when it would overlap either player or when a target revision changed. Preserve deliberate removals on **G then 3** and damage on **G then 1**. Report who needs to step clear. Recheck eligibility on confirmation.

### 5.4 Editing together and breaking things

Keep SPEC-95 drafts local. Confirm against the current pad revision. Simultaneous launches there create at most one ride. Replicate its grid ID, layout slots and live bindings.

**B** creates a local ghost. Send a deliberate fit, pull or patch with grid, local footprint, turn, expected instance and revisions. Recompute reach, sight line, both suit volumes, seat access, travel, support and ownership on the host. Disallow deliberate removal of occupied fittings or support under a companion. Derive each operation's complete read and write set on the host. Commit the live assembly, plan changes, updated mass, query shape and wake together. Keep a pending outline until the receipt and its commit arrive. A rejection refreshes the ghost and names the conflict. Never silently resubmit.

Two operations sampled at ride revision 40 contend even at opposite ends of the same ride. First success produces 41. The second sees a conflict, aims again and may produce 42. Edits to independent rides can both succeed. Validate adjacent bank revisions for cross-brick changes. A fit committed before an impact can be destroyed in that tick. Return the successful fit and the subsequent loss in order, leaving the plan intact.

**X** recomputes a cut from authoritative aim. Replicate exact changed masks, exposed neighbours, damage, detachments and resulting revisions. Couple parent removal and child creation in one commit. Never emit a detached piece twice as debris. A missing revision invalidates the entire dependent transaction. The guest cannot decide collapse by replaying the cut.

Share enamel discoveries in Playground. **C** remains driver-only. **T** permits one shared optional patrol associated with its calling driver. Reject competing calls, disengage on caller exit and present the same outcome to both players. Exclude deliberate player damage. Retain normal terrain and vehicle collision damage. Hold **Tab** for companion bearing and range. Only the host advances the shared cycle with **N**. Replicate phase offset, transition start tick and destination offset with the current host tick. Derive elapsed time from that tick. Keep the same materials through changes of light.

### 5.5 Replication, relevance and prediction

Keep lifecycle, decisions, occupancy, changed geometry, repairs, plans and item moves on the reliable stream. Number commits consecutively even when individual motion samples are dropped. Apply all the pages of a commit together, once, before presenting it. Order effects by commit and event ordinal. Send independent absolute motion snapshots every two ticks with host tick, latest required commit, control generation and acknowledged motion sequence. Discard old samples. Hold newer ones until their prerequisites exist. Never interpolate across a teleport, seat change, split or ID reuse.

Always include both actors, their rides, carriers, connected loads, pending targets and active threats. Prioritize nearby moving bodies, then oldest unsent bodies by stable ID. Send distant settled poses on change. Keep a cheap identity and revision index for distant regions. Before enabling interaction or prediction in a newly approached region, supply its current geometry and all supporting references. A removed region retains its last commit and tombstones until a fresh baseline supersedes them. Test two players driving apart, editing and exchanging places.

Start remote presentation six ticks behind the host. Extrapolate for at most twelve ticks, then hold and display connection status. Interpolate seated or supported actors relative to the same sampled carrier pose. Predict only the local free Diver or continuing driver using an isolated motion copy and confirmed support geometry. On acknowledgement restore the matching authoritative pose, velocities, suspension and fuel, then replay later motion samples against valid geometry. Discard prediction on generation changes, correction through solid space or missing history. Blend small visual corrections over six frames. Snap large or unsafe corrections. Prediction never emits edits, damage, rewards or impulses into the valley.

### 5.6 Leaving and resuming

**Esc** releases the pointer and neutralizes local inputs while the host clock continues. Show **Leave**, **Rejoin**, **Remove guest** and **End session** only where applicable. Keep reset unavailable until the host ends sharing and separately confirms reset.

- On loss, clear levels and cancel undecided edges with recorded results. Release the seat using forced exit rules. The ride keeps its momentum and damage. Keep the detached participant record and its last safe state for 1,800 ticks without an obstructing body. Guest freezes input and offers retry or leave. Never continue a writable copy of the host world.
- Rejoin requires a valid unexpired resume credential bound to the same epoch and actor. Rotate the credential and connection generation, rebuild from a fresh baseline, validate a clear return near the last safe point and restore control on foot. Reconcile pending keys with the receipt journal before new actions. Explicitly cancel any issued yet unseen sequences in the negotiated gap. Resume above the agreed high-water mark with fresh neutral levels.
- Voluntary leave, removal or expiry retires the reservation and credentials. Require a fresh invite and actor ID. Host shutdown ends sharing. Drop late packets, unsubscribe handlers, drain owned work and dispose peer resources once. A continuing host returns to Solo with all committed changes. A guest leaves with no copy of session stock.

**Departure and custody.** DUO-008 publishes an internal departure request through the coordinator using a synthetic inventory in Playground tests. Keep the base independent of HAUL and KEEP. The future Expedition adapter handles the following decisions through the validated transfer path.

1. On transport loss, cancel pending holds, close offers and release hand cargo exactly once at the last valid support with inherited motion. If placement fails use a sealed local recovery bundle. Keep installed equipment on the reserved participant during the 1,800-tick return window. Resume preserves those bindings. Neither loss nor reconnect automatically banks a prize.
2. On removal, expiry, voluntary leave or ending the shared world, settle the absent participant before retiring live actor references. Restore of a world with an absent guest requests the same operation. Use a durable settlement key comprising WorldId, participant slot and that slot’s monotonic admission number. Reuse the admission number on reconnect. A completed settlement returns the recorded outcome on every retry.
3. Move remaining personal equipment into that participant’s labelled return locker, preserving item IDs, charge and case contents. If the locker is full or gone use a sealed recovery bundle with a stable fixture ID and one socket per item. Leave contested goods at the last valid location in the source region. Never move them across a job boundary. If no safe destination exists, retain the unresolved participant and original custody until a valid destination is prepared. Block reuse of the slot. Publish the receipt, changed locations and release of the old actor atomically.
4. KEEP will capture participant slot, admission number, outstanding settlement, receipt and gear locations at one committed tick. Release gear only through an authenticated slot claim or explicit host transfer checked against storage capacity. No display name or recycled peer slot is proof of identity.

## 6. Public API and handoffs

DUO-001 must specify the accepted signatures and version policy. Suggested internal operations are `Submit(intent)` returning pending or rejected, `Resolve(tick)` producing ordered decisions, `Capture(committedTick)` returning owned pages and `Apply(page)` returning staged, installed or resync required. None exposes App types to Net. Only the owner applies an accepted change. Failed staging leaves the previous complete state visible.

| Consumer | Additional proof when integrated |
|---|---|
| DVR | A consenting wearer and the other actor must be distinct. Check consent, pack revision, face and load at commit. Movement, withdrawal or loss of either peer cancels an invalid pending fit. |
| HAUL | Identify each owned part by world-unique ItemId. Replicate its revision, definition, condition, paint, location and carrier or world pose. Validate both containers, item and actors. Publish one atomic source removal and destination insertion. Disconnect resolves held cargo through HAUL exactly once. Never mint another object from a repair plan. |
| KEEP | Only the host saves a committed Expedition. Restore WorldId and participant slot under a new epoch and newly authenticated connection. Discard old sockets, credentials and commands. Never restore a stale seat grant. |

Test the base with synthetic versioned items and a reset epoch. The real integrations belong to their consumer tasks.

## 7. Edge cases and failure behaviour

| Injected condition | Observable result and invariant |
|---|---|
| Duplicate F after the reply is lost | Same admission receipt, one occupant, no exit |
| Pull and board the same empty seat | Earlier workshop success invalidates the request. No phantom driver. |
| Remove the deck during a jump | One release velocity and one free Diver. No ghost floor. |
| Lose connection during a part transfer | Exactly one location before and after reconnect. Query the original key. |
| Skip a commit or corrupt a changed brick | Stop dependent interaction, request a bounded replacement and verify the same revision hash. Leave cleanly if recovery fails. |
| Old snapshot after slot reuse or restore | No change of pose, input, stock or clock |
| Malformed fragment, unsupported message or oversize expansion | Reject before allocation or mutation. Close the offending peer on protocol error. Preserve host play. |
| Host disappears during admission | Cancel staging and release resources. Keep the prior solo world. |

## 8. Performance budget

Start from the [existing transport constants](../../Assets/Game/Net/Protocol/NetProtocol.cs) of 1,200 unreliable bytes and 8 KiB reliable chunks. Budget 256 receipts per actor at up to 1 KiB each, 128 motion samples per actor at 128 bytes each and 4 MiB queued reliable data per peer. For two actors this is 544 KiB of record payload plus the queue. Stream baseline pages with acknowledged flow control. DUO-001 sizes staging and journal limits against a heavily edited valley. Enforce approved caps before allocation. Restart or refuse a slow join instead of growing queues indefinitely.

Measure join bytes and time to control, snapshot age, prediction error, resync count, bandwidth, main-thread time, allocations and peak memory including staged geometry. Compare solo and connected drives using [the performance policy](../06-performance-budgets.md). Numerical goals are advisory. Record misses and at most two initial tuning passes. Corruption, unbounded growth and leaks require repair.

## 9. Tasks

Paths use `Assets/Game/` unless rooted in `docs/` or `tools/`. Bare filenames use `App/Drywake/`. Put ground tests in `Tests/EditMode/App/` and `Tests/PlayMode/App/`, transport tests in `Tests/EditMode/Net/`. Use [the proof policy](../05-testing.md) for each increment.

### DUO-001 — Specify ground authority and public contract types
- **Milestone:** M4
- **Tier:** frontier — role and protocol changes
- **Depends on:** WLD-023
- **Do:** Trace Solo boot, retained Net and ground writers. Obtain the ADR covering role selection, identity, authenticated transport, caps, schemas, reader compatibility and disposal. Land approved types and golden byte fixtures.
- **Files:** docs/decisions/, docs/01-architecture.md, Net/Protocol/, App/Drywake/GroundSession.cs
- **Acceptance criteria:** Every replicated field has a writer and lifetime. Old readers refuse the ground protocol. Solo opens no socket.
- **Tests:** AssemblyRulesTests, NetWriterRulesTests, GroundProtocolTests covering round trip, truncation and wrong version.

### DUO-002 — Admit one invited peer
- **Milestone:** M4
- **Tier:** frontier — private admission and lifetime
- **Depends on:** DUO-001
- **Do:** Implement §5.1 through reservation, UI focus, discovery toggle, error handling and revocation. Keep admission separate from spawning.
- **Files:** Net/Transport/, App/Drywake/DrywakePlayer.cs, App/Drywake/PilotHud.*
- **Acceptance criteria:** Two players reach a confirmed reservation. Replay, a third person, decline and mismatched content leave the host running.
- **Tests:** GroundInviteTests and DrywakeSessionMenuTests cover cancellation, expiry, blocked port and repeated entry.

### DUO-003 — Step two live Divers in one valley
- **Milestone:** M4
- **Tier:** frontier — deterministic actor migration
- **Depends on:** DUO-001
- **Do:** Extract actor state and deterministic input scheduling. Drive both through real local fixtures. Separate view selection, pack and recovery state.
- **Files:** App/Drywake/DriveSimulation.cs, DriveDiver.cs, Valley.cs, DiverView.cs and DrywakePlayer.cs
- **Acceptance criteria:** Both actors move independently. Solo replay preserves boarding and motion. Losing one input stream neutralizes only that actor.
- **Tests:** DrywakeTwoActorTests vary frame cadence, sequence gaps, duplicate edges, charge and focus.

### DUO-004 — Join a changing world and install ordered commits
- **Milestone:** M4
- **Tier:** frontier — atomic snapshot handover
- **Depends on:** DUO-002, DUO-003
- **Do:** Stream the baseline and catch-up journal, admit safely and enable two live clients on foot. Include authorization, command receipts and state hashes.
- **Files:** Net/Replication/, App/Drywake/GroundSession.cs, Valley.cs and DrywakePlayer.cs
- **Acceptance criteria:** A join during an edit sees the committed valley once. Cancelled or corrupt staging spawns nobody.
- **Tests:** GroundJoinTests vary fragment order, baseline age, blocked spawn, hash mismatch and journal overflow.

### DUO-005 — Share vehicles and transfer at speed
- **Milestone:** M4
- **Tier:** frontier — moving frames and correction
- **Depends on:** DUO-004
- **Do:** Implement §§5.3 and 5.5 for actors, seats and carriers. Support independent drivers, passenger boarding, local prediction and blocked recovery.
- **Files:** App/Drywake/DriveDiver.cs, DriveSimulation.cs, DeckSurface.cs, DriveSuspension.cs and Net/Replication/
- **Acceptance criteria:** A seat race has one winner. Passenger controls never steer. Jumping or ejecting from a turning carrier inherits velocity once.
- **Tests:** DrywakeSharedRideTests plus DrywakeCarrierTests exercise seat loss, blocked exits, late throttle and deck revision changes.

### DUO-006 — Build on a friend's chassis
- **Milestone:** M4
- **Tier:** frontier — concurrent commits
- **Depends on:** DUO-005, RIG-003
- **Do:** Validate both builders and complete revision sets. Keep previews local. Replicate launches, live changes, plans and a synthetic item transfer.
- **Files:** App/Drywake/Workshop.cs, WorkshopGhost.cs, MotorPool.cs and Net/Replication/
- **Acceptance criteria:** Two simultaneous claims produce one change. Both players see the reason and can continue. Independent edits survive repair.
- **Tests:** DrywakeJointBuildTests exercise revision 40, occupied supports, duplicate pulls and one-item contention.

### DUO-007 — Keep distant changes and destruction consistent
- **Milestone:** M4
- **Tier:** frontier — causal dependencies and relevance
- **Depends on:** DUO-006
- **Do:** Implement region refresh, exact deltas, detachments, patrol, enamel, journey and light synchronization. Include carrier and item references across visibility changes.
- **Files:** App/Drywake/Badlands.cs, VoxelBank.cs, WardenFlight.cs, Expeditions.cs, DayCycle.cs and Net/Replication/
- **Acceptance criteria:** Players exchange regions and drive through each other's cuts. Losing a seat or support yields one release and one matching wreck.
- **Tests:** DrywakeSharedValleyTests cover shared paint, duplicate loss, stale chunk reuse, late dusk join and restored intake.

### DUO-008 — Resume without duplicating actors or items
- **Milestone:** M4
- **Tier:** frontier — identity across failure
- **Depends on:** DUO-007
- **Do:** Implement §5.6 including receipt reconciliation, expiry, removal, return to Solo and clean shutdown.
- **Files:** App/Drywake/GroundSession.cs, DrywakePlayer.cs, PilotHud.* and Net/Transport/
- **Acceptance criteria:** Rejoin before expiry restores one actor on foot. Old traffic cannot control the new occupant. Host keeps edits.
- **Tests:** GroundResumeTests cover loss before commit, after commit, at expiry, after credential rotation and after host shutdown. Exercise repeated departure, occupied locker and a nested case with synthetic custody records.

### DUO-009 — Reproduce network faults and compare committed worlds
- **Milestone:** M4
- **Tier:** frontier — failure isolation
- **Depends on:** DUO-008
- **Do:** Build a seeded delivery harness with loss, delay, reordering, interruption and message corruption. Record first divergent ID, tick and field. Guard both processes.
- **Files:** Tests/EditMode/Net/, Tests/PlayMode/App/, tools/playtest/
- **Acceptance criteria:** Every §7 row has a failing control and passing recovery case. A planted divergence is detected. No leaked sessions.
- **Tests:** GroundFaultTests replay §11 with reversed arrival, repeated joins, scene reload and delayed acknowledgements.

### DUO-010 — Drive the shared Playground on Mac and Windows
- **Milestone:** M4
- **Tier:** frontier — integrated acceptance
- **Depends on:** DUO-009
- **Do:** Run §11 with both host assignments. Review paired native footage, state reports, lifecycle and solo regressions.
- **Files:** docs/QA-PLAYGROUND.md, docs/WINDOWS.md, tools/playtest/README.md and docs/design/wasteland/
- **Acceptance criteria:** Both assignments complete the route, interruption and successful return to offline play with free stock. Document unresolved visual or human findings separately.
- **Tests:** Compile, functional EditMode and PlayMode suites, asset audits, two native player pairs and independent system review.

## 10. Open questions

| # | Question | Default if unanswered | Decider |
|---|---|---|---|
| 1 | How do friends meet? | Start with private trusted LAN invitations and optional nearby discovery. Internet relay requires a provider decision. | Owner |
| 2 | How long does a lost guest retain their place? | Release control on loss and reserve the participant for 1,800 ticks. | Lead |
| 3 | Which discoveries and risks are shared? | Share world changes, enamel and one caller's patrol. Exclude deliberate player damage. | Lead |

## 11. References and playable evidence

Follow [guarded builds](../08-tools.md), [Windows play](../WINDOWS.md) and the [manual drive](../QA-PLAYGROUND.md). Record both binary hashes, common revision, devices, logs, setup, real inputs, staged conditions and two synchronized native videos. Repeat with host and guest reversed.

1. Drive solo, change a guard, invite while moving and confirm the prior edit. Race for one seat, share a ride, switch views and test a denied recovery.
2. Walk Breakwater's deck under acceleration, eject at speed, land under pack power and reboard a separate ride. Race a pull, repair and verify the winner's plan. Separate, cut a passage, reunite and drive through it.
3. Disconnect during a committed change before its receipt arrives. Rejoin, verify one result, then try an expired credential. End sharing, pause solo and reset. Check teardown and another launch.
4. Run the same scripted actions at clean loopback and with 100 ms round trip, ±20 ms jitter, 3% packet loss and a one-second blackout. Compare hashes at matching applied commits over sorted authoritative records, excluding interpolated poses. Compare motion against the exact acknowledged samples separately. Preserve the first discrepancy and reproduction seed.
5. Compare both screens with [SPEC-94 §5.4](SPEC-94-wasteland.md) and the [approved originals](../design/wasteland/approved/README.md). Inspect both compositions at day, dusk and midnight and uninterrupted stationary and driving transitions. Check the other Diver's suit, wear, visor and repaired paint in the Switchyard, at a fresh cut and leaving the bore. Log visible differences and correction jumps.

### Optional follow-up after DUO-010 — Internet invitations and matchmaking

**A private game across two networks.** Scope each row as a separate follow-up task if Frank selects this path. No service setup, external invitation, purchase or publication is authorized here. Develop against a local relay double until a provider and budget are approved. Keep LAN and offline play available when provider services are absent.

| Step | Implementation boundary | Failure and proof |
|---|---|---|
| Decide transport | Compare region coverage, reachability, per-session cost, retention, supported desktop players and shutdown guarantees. Record the provider, authenticated transport, identity binding and session limits in an accepted ADR. | A missing provider disables only internet play. Verify no external lookup at solo boot. |
| Reserve privately | Host selects **Invite over internet**. Request a short-lived relay reservation for one peer. Use a request ID, reconcile a timed-out reservation before retrying and bind it to this host session. Show pending, cancel and expiry. | Cancel during allocation, duplicate the reply and simulate lost acknowledgement. Release any orphan exactly once or confirm expiry. |
| Exchange invitations | Give the host an opaque one-use invite to share privately. Resolve it through the chosen provider. Show mode, compatibility and region. Obtain explicit guest consent to leave local play and host approval before consuming the slot. | Two simultaneous claims admit at most one guest. Expired, forwarded after use, declined and revoked invites cannot trigger a baseline. Scrub tokens from logs and captures. |
| Connect through the relay | Bind the accepted peer to the existing generation and DUO handshake. Keep the relay outside simulation, custody and world storage. Run the same baseline, commits and resume path. | Change the guest network mid-drive. Reauthenticate within the existing grace period or settle once at expiry. Old paths cannot submit controls. |
| Close and verify | Revoke the invite and release reservations on exit, cancellation or host removal. Record sanitized connection stages, regional latency and cost. | With authorization, repeat §11 from two unrelated networks, reversing platforms. Simulate provider loss before and after admission. Host preserves its world. Guest returns to a clear retry or leave screen. |

**Optional public matching.** A separate decision would require explicit opt-in, compatible mode and content, language and latency preferences, a cancellable queue, mutual confirmation, block and report controls and safe removal. Hide private worlds, network addresses and invite secrets. Begin with disposable Playground sessions. Before launch demonstrate a blocked pair cannot rematch, simultaneous accepts cannot overfill a slot, abandoned reservations expire and an outage returns both people to offline play.
