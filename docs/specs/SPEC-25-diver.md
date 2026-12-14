# SPEC-25 — A Diver who can carry and lend a hand

| | |
|---|---|
| **Status** | Proposed implementation after the accepted solo MVP. Values are initial fixtures. |
| **Area code** | DVR |
| **Module(s)** | Game.App, Game.Input, Game.Net, Game.Data |
| **Depends on specs** | SPEC-94, SPEC-02, SPEC-03, SPEC-96, SPEC-97 |
| **Milestone** | M4 · see [playable sequence](../ROADMAP.md) for release order |

[Start here](../POST-MVP.md) · [Current writers](../01-architecture.md#8-state-ownership-single-writer) · [Acceptance](../05-testing.md)

## 1. Purpose

At a flooded wreck, I can get my boots onto the hull, offer my pack to a friend, feel their addition on the next jump, board an open seat and shed the load if it strands me. On my own I can finish the same route with a stock pack and a tow.

## 2. Scope

Keep the current walking, steering and flight curves as zero-load references. Add reliable hand interactions, loaded clearance, two further suit silhouettes, the horizontal pack and a small device family. Test each in first and third person, both on land and on moving supports. HAUL owns what is in the hands. DUO owns delivery of the request. This spec owns who may use the pack and how the body responds. No personal stat tree or weight debuff on vehicle controls.

## 3. Decisions

### Reading the body

Preserve the approved ivory Diver, cyan visor, scarlet scarf, heavy boots and two exhaust ports. A second suit has a narrow mineral sampler’s hood, asymmetrical ceramic elbow guards and a rolled gaiter. A third has a wide line worker’s brow, a split coat and exposed ankle braces. Put the three on the same skeleton, collision envelope and hand anchors. Swapping at a Belfry mirror changes only appearance. Check seat clearance and scarf clipping for all three against Needle, a roofed Keel and the hauler. The head and local pack may hide in helmet view. Their shadows and remote models remain.

### What feels different with weight

Extra mass is the sum of occupied pack loads including their contents plus hand payload, in kg. Never count rack or vehicle mass twice. Cap the pack alone at 26 kg, hands at 18 kg and combined wearable plus hand load at 32 kg. A freely hanging tow is a separate coupled body. Let m be the combined load. Scale the single 7.5 m/s ground target by 1 − 0.01m, ground acceleration by 1/(1 + m/80), and vertical jump launch by sqrt(80/(80+m)). Leave airborne horizontal momentum alone on a fit, drop or exit. Preserve the 0.105 s grace, 0.135 s buffer and 0.155 s ignition behaviour in DriveDiver. Apply 80/(80+m) to the upward thrust contribution before gravity. Fuel burn per second is 0.34 × (1 + m/80) × active jet factor, safe recharge remains 0.48. A 12 kg case alone gives 6.60 m/s at full input. Zero load follows the original arithmetic path. These are tuning defaults, record actual loaded reach before placing required ledges.

## 4. Data model

| Record | Required fields and owner |
|---|---|
| Suit | Stable actor, cosmetic definition, palette, support ID and local feet, stance, hands mode, energy and pose events. DriveSimulation per actor. |
| Pack | Wearer, pack revision, open-for-help flag and four face records. A face points at a single item with facing and revision. Derive mass, thrust and clearance on commit. |
| Attachment | Definition, occupied cells relative to the mounting plane, required faces, outlet and swept clearance, dry and maximum gross mass, active mode. One primary face owns the load even if several faces are reserved. |
| Ground support | Boot contact, relative motion, support identity, local pose and revision. Check the loaded envelope at ordinary steps. |
| Hand action | Actor, item, operation, target revision, hold start, last valid tick. A hold is a cancellable intent. Only completion can change custody. |

Proposed body-local basis is +Y up, +Z forward, left/right from wearer. Take the centre of the pack shell from the actual harness attachment, never the camera. Two adjacent 0.50 m squares make the horizontal 2×1 shell. Pilot a 0.25 m shell depth. Left/right centres at X = −0.25/+0.25 m. Top faces Y = +0.25, normal +Y. Rear faces Z = −0.125, normal −Z. A half spans two 25 cm build cells horizontally. Top usable footprint 2×1 cells, rear 2×2. Snap root to the face centre or the selected subcell for a smaller part. A quarter turn rotates around the outward normal. Reserve actual cells in one shared pack-local grid so the rear lip and a tall top device cannot interpenetrate. No recursive sockets. Keep exhaust, head, arms and hand paths clear.

## 5. Systems, services and flow

[TIDE §5.5](SPEC-36-living-ocean.md#55-let-the-diver-go-anywhere-the-body-fits) extends locomotion to deep water. Use the same suit, four faces, hand limits, clearance and passenger identity. Preserve free swimming with an empty pack.

### 5.1 One pointed action

1. Extend PlaygroundActions with a rebindable **Use** (default E on foot outside build mode, leave airborne ride yaw alone), **Shed** (J) and **Offer pack** (P). Move the Playground Forge pickup from F to Use when this ships. Reserve F for seats after that migration. Test the overlap with a parked Lantern and keep the current find until the new action succeeds. In build mode E still patches. A menu consumes all gameplay edges. After closing it require release before use. Use the centre ray plus the existing body occlusion test. Cast to 2 m from the eyes and require a clear hand-to-grip sweep no longer than 1.6 m. Prefer the nearest visible usable surface. Tie break by stable target then face ID. No interaction through a thin wall.
2. For a loose piece, E grabs or places. For a secured piece the prompt says what will be released, wet mass and hold time. Show progress at the contact, play a latch click only on the accepted tick. Walking out of reach, entering a seat, support loss, another successful edit or damage to the grip cancels. After rejection name the reason and keep the original load.
3. Keep one dry pace, with proportional stick input. A wall cannot initiate a pull-up, a climb or a charge refill. Use ordinary grounded steps up to 0.39 m. Check head, hands and mounted cargo against the entire path. Leave a blocked load on its last clear support. Use ramps or stairs for required routes. Tap Space to jump and hold to ignite the pack. Shift still powers vehicle and underwater jets.
4. Resolve moving steps in support space. On a cut or departure, inherit point velocity once. A tall lip needs a real jump, thrust or another route. Test shoulder and helmet views. The body and camera must agree.
5. Apply the [Playground boarding rule](SPEC-94-wasteland.md#52-the-diver-is-the-player) before showing the seat prompt. Send the resolved seat to [the host](SPEC-96-ground-coop.md#53-two-bodies-and-one-ride) with the targeted seat and observed occupancy. A racer cannot win the driver seat by retrying a stale passenger request.

### 5.2 Friend-only build

Wearer taps P on foot. Expose four small edge lights for 600 ticks, or until closed, seated, airborne or disconnected. A nearby second actor uses B on the offered pack. Replace vehicle snapping with face picking only while aiming at that shell. Show the actual rotated device, reserved neighbours, current and projected kg, predicted pace change and why a bad placement fails. Revalidate distinct actors, offer, both support states, line of sight, reach, item custody, gross weight, exhaust and body volume, then commit the item and pack revision together. A local fake guest or a replayed command cannot bypass the identity check. Friends can pull a device under the same offer. The wearer may switch, disable or shed it at any time but cannot self-install. A prank load is possible within the accepted limit. The wearer always has an exit.

J tap disarms powered additions and opens a four-face picker. Release the selected device on confirm. Hold J for 30 ticks for emergency shed of all, bypassing the offer. Validate a free drop location from ground, rear and side candidates, matching support velocity. In a sealed cab try an empty rated rack, then the first valid outside release at safe stop. If none fits, keep the item physically attached but inert, queue retry and display **Unload blocked**. No mass relief until release. A co-op disconnect clears the offer and queued attach, never the installed payload.

### 5.3 Device fixtures

| Device | Envelope and dry mass | Player consequence |
|---|---|---|
| Marker lamp | 1×1 base, one cell out, 2 kg, any face | User toggles from pack picker. Light shows a companion’s landing patch. No extra thrust. |
| Survey case | 2×2 rear, one out, 4 kg plus up to 8 kg | One small sample. A 9 kg sample is refused even in an otherwise empty pack. Contents follow the case. |
| Assist bell | One rear half, 2×2×1, 7 kg | While flying add 18% thrust before the 80 kg factor, 30% more fuel burn per active bell, at most two. A blocked outlet cancels that bell only. Apply the pair additively. |
| Lookout | One top half, 2×1×2, 9 kg | The wearer marks a visible game warden through the picker. Emits a short identifying pulse at most once per 180 ticks. Fold in seats, clear target on obstruction. An optional later automatic version uses the existing game encounter rules with owner enable and friendly exclusion. |

Test a loaded case, lamp and assist bell together (21 kg). A top lookout would bring it to 30 and must fail. A seat may stow predefined folded devices, never silently delete a pack model to make room. Check the authored folded volume and ejection sweep. Show **Rear case blocks this seat** before boarding. If the seat is lost use the existing forced exit safety search, expanding for the loaded shape. The pilot and devices inherit the seat point velocity exactly once. On reboarding, handling sees the additional cargo at the occupied anchor, removed on exit.

## 6. Public API and integration boundaries

Keep the input map in Game.Input, the ray, clearance and per-pilot transitions in Game.App.Drywake. DiverView reads joint goals, TurbineTrail reads actual outlets, PilotHud displays prompts. HAUL validates item movement, DUO authenticates the actor. Propose a per-pilot snapshot and requests under DUO-001. A successful attach updates the source, pack, prompt and movement before the next integration. No view may change fuel or colliders. Solo harnesses can supply a second actor for tests, never to unlock self-fitting in a normal game.

## 7. Edge cases and failure behaviour

Recheck opposing simultaneous requests against the same face. Lower ordered valid request wins. At exactly 26 kg accept, one gram over reject. Empty charge, blocked thrust or a lost device must leave a safe foot route. In a low tunnel disallow a growth that starts in rock. If the support is removed under a hanging pilot, no stale local teleport. On quit persist stable attachments and contents, discard hand action progress and open invitations. On resume use the saved stable support or a validated clear landing.

## 8. Performance and resource lifetime

Four face records per pilot, fixed clearance scratch, no per-frame allocations for fit previews. Rebuild occupancy on revision. Sample only active sockets. Pool ribbons and small puffs. Record two loaded actors on a moving deck before spending either optimisation pass.

## 9. Tasks

### DVR-001 — Unify hand targeting and contextual prompts
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-023
- **Do:** Route actions by focus and physical aim. Add a two-target and occluder scene.
- **Files:** PlaygroundActions, DrywakePlayer, PilotHud, Valley
- **Acceptance criteria:** F stays seat-only, E takes the nearer usable object and E in B never grabs. One press never activates two actions.
- **Tests:** DrywakeUseTests at zero and six ticks per frame, wall, pause and remap.

### DVR-002 — Keep loaded movement clear on steps and moving decks
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** DVR-001
- **Do:** Sweep the loaded body over low steps in the support frame. Retarget hands to the carried article.
- **Files:** DriveDiver, DeckSurface, DiverView
- **Acceptance criteria:** Walk a 0.25 m tread. Stay blocked at a 0.8 m lip. Cut the support and fall with matching velocity and no fuel refill.
- **Tests:** DrywakeStepTests cover a low step, raised lip, wet bank, low roof, support loss, jump grace and intentional boost.

### DVR-003 — Model the shell and its four independent faces
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** DVR-001, RIG-002
- **Do:** Author the 2×1 shell, both normal bases, reserved cells and folded seat bounds.
- **Files:** DiverView, WorkshopGhost, suit definitions
- **Acceptance criteria:** Four small lamps fit, an overlap across top and back fails. Inspect all four rotations.
- **Tests:** DrywakeHarnessTests with measured cells, head sweep and exit volumes.

### DVR-004 — Add devices and load response
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** DVR-002, DVR-003
- **Do:** Implement §5.3, include inertia, active state and on-foot release.
- **Files:** DriveDiver, DiverView, TurbineTrail, pilot HUD
- **Acceptance criteria:** Compare reference pace, jump and burn, clamp empty charge, retain mass until actual drop.
- **Tests:** DrywakePackTests for 0, 12, 21 and 26 kg plus overload, seat and hover exit.

### DVR-005 — Permit a second Diver to service the pack
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** DVR-004, DUO-006, HAUL-003
- **Do:** Validate offer, custody, action order, cancellation, shed and reconnection.
- **Files:** Ground requests, Workshop, co-op tests
- **Acceptance criteria:** Two people fit, enter, leave and drop one case that the second player can retrieve. A solo spoof and stale request both fail.
- **Tests:** DrywakePackPairTests plus two native views under lost acknowledgements.

### DVR-006 — Ship two suit variants and audit the body
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** DVR-004
- **Do:** Bake and select variants, retarget IK, inspect under dusk and in a narrow cockpit.
- **Files:** ArtSource/Wasteland, ModelLibrary, DiverView, PilotHud
- **Acceptance criteria:** The same clearance works across all three and both views. Save only cosmetic keys when KEEP is present.
- **Tests:** Suit silhouette sheet, loaded walk, jump and moving ejection clips, no hidden local shadow regressions.

## 10. Open questions and working defaults

Use 26 kg and a short offer as the first co-op playtest. Check whether the loaded pace and trust window feel fair. All suits start cosmetic. Default to a spotting module for the first top-mounted device. The active alternative remains a separate balance check.

## 11. References and native proof

[Four-face decision](../decisions/ADR-0126-wasteland-study.md) · [Current movement](../../Assets/Game/App/Drywake/DriveDiver.cs) · [Existing limbs](../../Assets/Game/App/Drywake/DiverView.cs) · [Inputs](../../Assets/Game/Input/PlaygroundActions.cs)

Film the same takeoff from both viewpoints with zero, 12 and 21 kg. Pair it with fuel, support, relative speed and position series. Then show an uncut friend fit, rejected overload, departure, safe shed and retrieval. Inspect the remote pose, especially the two missing-frame risks during the transition from seat to boots.
