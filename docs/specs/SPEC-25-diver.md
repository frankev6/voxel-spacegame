# SPEC-25 — Four characters with a shared jetpack layout

| | |
|---|---|
| **Status** | Revised proposal under review. WLD-037 and WLD-038 cover character studies only. Wait for character selection and inventory scope before implementing these tasks. |
| **Area code** | DVR |
| **Module(s)** | Game.App, Game.Input, Game.Net, Game.Data |
| **Depends on specs** | SPEC-94, SPEC-02, SPEC-03, SPEC-96, SPEC-97 |
| **Milestone** | M4 · see [playable sequence](../ROADMAP.md) for release order |

[Start here](../POST-MVP.md) · [Current writers](../01-architecture.md#8-state-ownership-single-writer) · [Acceptance](../05-testing.md)

## 1. Purpose

I pick my character at the beginning of a playthrough. My friend crosses a flooded cut overhead. I take the low route and brake inside the tunnel to see what we almost missed. We can each fly, swim and drive the same car. Switching seats leaves my body, charge, inventory and equipment with me.

## 2. Scope

Keep the existing solo Diver as the all-rounder and the reference for movement, feedback and size. Compare [all four pilots](../design/wasteland/field-guide/index.html#content) before selecting anything for production. The studies show travel and seated poses. They do not establish dimensions, animations or clearances. Test the three specialists alongside the Diver. Each should change which path you prefer while keeping every required route open.

Use the [current inventory direction](../design/wasteland/field-guide/index.html#inventory). Retire the offer window, friend-only fitting, manual carrying and forced shedding from the earlier proposal. The earlier HAUL tasks need reconciliation before implementation. No new dependencies on the campaign, economy or a fixed home.

## 3. Decisions

### Common controls and different routes

- Give each character one ground pace at full input. Preserve proportional stick input, tap to jump, hold for jet thrust, swimming, underwater jets, ordinary steps and high-speed ejection. No sprint modifier, ledge grab or wall recharge. Use the existing 7.5 m/s Diver as the comparison.
- Start with one test cut. Put a reachable parking apron across the water. Offer a longer dry rim with two breaks, an open span with a high lip and a flooded shortcut with a bend. All pilots must reach the far seat without a relic or a second player. Run the unmodified Diver first. Record the crossing time, charge at the far bank, number of forced stops and failed landings.
- Change one advantage at a time. For a runner, test ground speed and forward takeoff. For a glider, test reduced sink when thrust is released in open air. For a swimmer, test steering and braking in current. These are proposed comparisons. If one body wins every route or the same line always wins, revisit geometry and tuning before adding abilities. Specials should use the existing movement inputs.
- Measure takeoff, landing and water entry in both views, including after ejection. Compare empty, partially depleted and fully drained charge. Follow the requested [empty-charge recovery](../design/wasteland/field-guide/index.html#navigation) when it lands. Preserve the current flight curve as a control.

### Shape and fit

A character may have any body plan that works in the shared seats. Author pilot-specific contacts for walking, resting, steering, tools and swimming. In the artwork, Jackal sits on its haunches, Kestrel folds its wings and Brine coils its lower arms. Test stable silhouettes from a distance. Check body, pack, outlets, controls, camera and exit paths against a saddle, roofed cab and passenger seat at actual game scale. A seat pose may fold appendages. It cannot rely on scaling the pilot down or making an appendage disappear for other players.

## 4. Data model

These records describe the information needed for a trial. Agree the shared contracts separately before changing runtime types.

| Record | Required fields and owner |
|---|---|
| Pilot | Stable actor and character keys, current locomotion state, support and local contact, seat, pose, velocity, charge. DriveSimulation owns movement per actor. |
| Character definition | Stable key, reference pace, movement settings, travel and seated bounds, art groups, attachment and control frames. Render geometry follows the simulation. |
| Pack | Wearer, revision, four slot references. Each slot is empty or points to a relic instance. Derive active effects from committed equipment. |
| Relic | One identity and rolled properties that survive transfers. Exactly one location among inventory, pack and vehicle. Inventory shortcuts reference an identity and never own an additional copy. |
| Support | Stable ID, local contact point and relative motion. Resolve moving ground before computing departure velocity. |

Keep the horizontal **2 × 1** housing across the back. Use the actual harness frame with +Y up, +Z forward. Left and right centres are X = −0.25/+0.25 m. Try a 0.25 m shell depth with top faces at Y = +0.25 and rear at Z = −0.125. Two faces point up and two back. Reserve clearance for all four, including sitting and turning. Test the pack empty and full. These dimensions start the fitting trial. There is no recursive construction on a relic.

## 5. Systems, services and flow

### 5.1 Action and movement

1. Resolve input focus before world actions. An inventory click, HUD interaction or workshop edit cannot also board a vehicle. Require a fresh edge after closing a panel. Keep the existing nearby find usable until its replacement is verified.
2. Use the [boarding rule](SPEC-94-wasteland.md#52-the-diver-is-the-player). Show and request the same reachable seat. Test the planned broader driver preference on a short, empty cab. Retain the aimed passenger seat when the driver is occupied or out of reach at the far end of a long vehicle. Reject stale occupancy at commit. Never pass through a wall.
3. Check ordinary steps up to 0.39 m in the support frame. Sweep the travelling body, pack and head. A 0.8 m lip needs a jump, thrust or another route. Preserve jump buffer and grace through normal steps. A removed support passes point velocity once.
4. Test [deep water](SPEC-36-living-ocean.md#55-let-the-diver-go-anywhere-the-body-fits) with the same actor, view and pack. A pilot crossing the surface must keep velocity, charge and control. All bodies can thrust underwater. Switch the outlet effect to bubbles.

### 5.2 Manage your own four slots

Open inventory, select a compatible relic, choose a free top or rear slot and confirm. Validate owner, source, target, revisions and compatibility together. Transfer the same instance and update the effect once. Removing it returns the same item to inventory. After any rejection, keep both locations and the active effect unchanged. A second actor cannot silently alter the wearer's pack. The [interactive mockup](../design/wasteland/field-guide/index.html#loadout) swaps occupied slots as an example. Decide swap behaviour with the inventory implementation.

### 5.3 Crossing and boarding trial

Use a basic movement relic as a test fixture. Measure the same pilot with it in inventory, on the pack and on a vehicle. Only the equipped target gains the applicable effect. Return it to inventory and compare the same run with baseline. Board while fully equipped, steer, swap perspective and eject at speed. Record controls, seat-point velocity and the next free tick. Immediate pack thrust must work before the first landing. Verify a failed exit leaves the seat occupied and the camera usable.

## 6. Public API and integration boundaries

Game.Input maps actions. Game.App.Drywake owns movement and local transitions. DiverView reads joint goals, TurbineTrail reads the authored outlets and PilotHud reads prompts. Inventory owns item transfers. DUO validates actor identity and ordering for shared play. Retain the single-player path. No presentation code may refill charge, move an item or alter collision.

## 7. Edge cases and failure behaviour

Reject a fifth slot, duplicate item, invalid target, stale revision or incompatible transfer atomically. Test a missing seat, a blocked roof, a cut deck, a disconnect during a transfer and a rapid air-to-water change. On forced ejection use the existing validated exit search. Never duplicate departure momentum. Once persistence exists, restore the chosen body and committed equipment by stable key. Discard uncommitted intent.

## 8. Performance and resource lifetime

Use four slot references per actor and fixed scratch for clearance. Rebuild occupancy on revision. Reuse pose and effect buffers. Measure seated and travelling actors on a moving deck before tuning.

## 9. Tasks

### DVR-001 — Unify interaction targeting and contextual prompts
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-023
- **Do:** Route actions by focus and physical aim. Add a two-target and occluder scene.
- **Files:** PlaygroundActions, DrywakePlayer, PilotHud, Valley
- **Acceptance criteria:** Resolve an empty cab, a distant driver and an occupied seat correctly. A menu or workshop consumes its own inputs. One press never activates two actions.
- **Tests:** DrywakeUseTests at zero and six ticks per frame, wall, pause and remap.

### DVR-002 — Keep each body clear on steps and moving decks
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** DVR-001
- **Do:** Sweep the pilot and pack over low steps in the support frame. Verify contacts against the actual pose.
- **Files:** DriveDiver, DeckSurface, DiverView
- **Acceptance criteria:** Walk a 0.25 m tread. Stay blocked at a 0.8 m lip. Cut the support and fall with matching velocity and no fuel refill.
- **Tests:** DrywakeStepTests cover a low step, raised lip, wet bank, low roof, support loss, jump grace and intentional boost.

### DVR-003 — Model the shell and its four independent faces
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** DVR-001, RIG-002
- **Do:** Author the 2×1 shell, both normal bases, reserved cells and folded seat bounds.
- **Files:** DiverView, pilot definitions, inventory preview
- **Acceptance criteria:** Four relic fixtures fit. Two upper and two rear positions remain usable while riding. Verify all four from front and rear camera angles.
- **Tests:** DrywakeHarnessTests with measured cells, head sweep and exit volumes.

### DVR-004 — Let a pilot equip and remove four relics
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** DVR-002, DVR-003
- **Do:** Implement §5.2 and §5.3 using the agreed inventory writer. Use one compatible fixture on a pilot and a vehicle in turn.
- **Files:** DriveDiver, DiverView, TurbineTrail, pilot HUD
- **Acceptance criteria:** Effects follow the equipped target once. Moving a relic frees its old slot and preserves its properties.
- **Tests:** DrywakePackTests for empty, full, invalid, transfer, repeated intent, seated and underwater use.

### DVR-005 — Protect personal pack edits in shared play
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** DVR-004, DUO-006, HAUL-003
- **Do:** Reconcile the older inventory dependency with the current direction. Verify ownership, transfer order and reconnection.
- **Files:** Ground requests, Workshop, co-op tests
- **Acceptance criteria:** Each player edits their own slots. A second actor, stale revision and repeated operation cannot replace or duplicate the equipped relic.
- **Tests:** DrywakePackPairTests plus two native views under lost acknowledgements.

### DVR-006 — Compare approved character bodies in motion and seated
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** DVR-004
- **Do:** Implement the approved playthrough choices, travel and seat poses. Compare paths across the cut in §3 with identical inputs and equipment.
- **Files:** ArtSource/Wasteland, ModelLibrary, DiverView, PilotHud
- **Acceptance criteria:** The Diver and all approved specialists can fly, swim, drive, build, eject and finish without a required relic. Each specialist has a measurable advantage over the Diver on its preferred route. The Diver remains viable across all three. Character identity follows the player, including after a seat swap.
- **Tests:** Route traces, quick silhouette comparison, moving exit in both views, underwater thrust, obstruction, four fitted slots and stock seat checks.

## 10. Open questions and working defaults

Keep the Diver as a choice. The owner has yet to select which [specialist studies](../design/wasteland/field-guide/index.html#content) enter production. Defer movement multipliers, occupied-slot swap rules and any save contract until their own trials. Review the earlier HAUL dependencies before scheduling.

## 11. References and native proof

[Four-face decision](../decisions/ADR-0126-wasteland-study.md) · [Current movement](../../Assets/Game/App/Drywake/DriveDiver.cs) · [Existing limbs](../../Assets/Game/App/Drywake/DiverView.cs) · [Inputs](../../Assets/Game/Input/PlaygroundActions.cs)

Compare the three routes with the same starting charge and log support, speed and arrival. Capture a short continuous exit, thrust and reboard sequence where timing matters. Use stills for seated clearance. Inspect the remote pose and the first free tick after departure.
