# SPEC-65 — First drive, accessibility and desktop delivery

| | |
|---|---|
| **Status** | Proposed work after the accepted solo MVP |
| **Area code** | UXD |
| **Module(s)** | Game.Input, Game.App, Game.Editor and player verification tools |
| **Depends on specs** | [SPEC-94](SPEC-94-wasteland.md), [SPEC-25](SPEC-25-diver.md) for contextual input |
| **Depended on by** | PROG uses the native evidence for release decisions |
| **Milestone** | M4 |

Read the [handoff](../HANDOFF.md), [architecture](../01-architecture.md), [design guide](../design/DESIGN-GUIDE.md) and [verification policy](../05-testing.md). This document proposes internal presentation and delivery work. Obtain an accepted ADR before changing shared contracts, assembly access, packages, writers or storage formats.

## 1. Purpose

Get from balcony to road without a briefing. Return with a gamepad, disable shake and retain preferences. Identify the exact player build and recover from a bad display choice without losing a world.

## 2. Scope

Keep the ordinary Playground launch, free workshop and current keyboard defaults. Surface Expedition, co-op and equipment actions only when their respective features exist and the current context allows them. [Construction](SPEC-95-vehicle-construction.md), [custody](SPEC-97-physical-salvage.md) and [session authority](SPEC-96-ground-coop.md) supply outcomes and rejection reasons. This spec owns how a player discovers, attempts and understands an action. PROG owns the final release gate.

Support keyboard and mouse and one gamepad on Apple Silicon macOS and Windows x64.

## 3. Decisions

1. [PlaygroundActions](../../Assets/Game/Input/PlaygroundActions.cs) currently exposes physical keys. Migrate to named actions behind Game.Input. One input event can satisfy one active binding. Generate hints and help from the effective mapping.
2. [DrywakePlayer](../../Assets/Game/App/Drywake/DrywakePlayer.cs) owns device sampling, menus, focus and pointer lock. Use the scene's existing UI Toolkit document. Replace the single formatted menu label in [PilotHud](../../Assets/Game/App/Drywake/PilotHud.cs) with focusable controls. Views submit requests and display results.
3. Preserve the approved scene, lighting cycle, suit, wear and ink. Use existing theme tokens and licensed SIL OFL fonts. Keep important information available through text and shape as well as colour, audio and vibration.
4. Keep preferences and hint history per user across Playground resets. Store no world state there.

## 4. Data model

| Proposed record | Fields and lifetime |
|---|---|
| Local preferences | Version, locale, units, display and UI scale, HUD mode, comfort flags, per-bus gains, captions, glyph preference, per-device sensitivities, bindings and dismissed hint IDs. App owns a validated copy. |
| Binding | Stable action ID, context, device layout, control path, press mode, axis sign, dead zone and inversion. Store overrides against versioned defaults. |
| Hint | Text key, action ID, required state, dismissal condition, priority, repeat delay and optional target ID and revision. Clear transient hints on scene exit. |
| Feedback | Committed tick, actor, event ordinal, reason key, source pose, parameters, duration and priority. Suppress duplicate presentation after catch-up or reconnect. |
| Build record | Source revision, dirty paths, Unity version, target, build type, app identity, library fingerprint, artifact checksum, tests, hardware, known limitations and evidence links. Archive outside imported assets. |

## 5. Systems, services and flow

### 5.1 The first minute

Start in control. Offer **Look around** once until the camera moves. Approach a chair to replace it with the effective binding, ride and seat role. Show the passenger limitation before boarding. After becoming the driver show acceleration and braking until the first moving stop. On foot after exit, offer bearings to the Switchyard. A player who jets straight off the balcony gets pack and landing help first. Never move the camera, block input or spawn an encounter for a lesson.

Use committed outcomes to retire hints. Suppress the same dismissed lesson across launches. **Help → First drive** replays the cards for the current device without moving the actor. Offer **Skip tips** immediately. A failed action names the obstruction and a useful next step, such as **Seat blocked · Move the guard**. Aiming away clears stale prompts immediately.

### 5.2 Controls and focus

Route input through the topmost context in order of binding capture, confirmation, menu, workshop, occupied seat and on foot. Sample once per rendered frame. Latch edges until the next tick and consume once. Clear pending edges, hold timers and captured pointers on focus loss or context change. Require release before a held button can activate its new meaning. Neutralize stale axes before reconnecting a device.

| Context | Keyboard and mouse | Proposed pad preset |
|---|---|---|
| Common | Mouse looks, F seat, V view, Tab local discovery, G recovery, Esc menus | Right stick looks, left directional button discovery, down recovery, Menu opens options |
| On foot | WASD one pace, F seat, Space jump or hold for pack, E Use, P offer pack, J shed, B workshop | Left stick moves proportionally, south jump or pack, west Use, left shoulder offer, right shoulder shed, up workshop, north seat, right stick click view |
| Driving | W/S forward and reverse, A/D steer, Shift boost, Space brake | Triggers forward and reverse, left stick steers, west boost, south brake, north exit, up view |
| Airborne ride | W/S pitch, A/D roll, Q/E yaw, Space slows spin | Left stick pitch and roll after recenter, shoulder buttons yaw, south slows spin |
| Swimming or amphibious driving | [TIDE §5.5](SPEC-36-living-ocean.md#55-let-the-diver-go-anywhere-the-body-fits) defines contextual swimming, depth, braking and purge | Use the same release gates. Provide a rebindable purge action. Keep exit, view and accessible help. |
| Workshop | Wheel selects, Q rotates, clicks fit or pull, E patches, B exits | Shoulder buttons select, north rotates, triggers fit or pull, west patches, east exits |
| Menu | Arrows or Tab focus, Enter confirms, Esc backs out | Directional buttons focus, south confirms, east backs out |

Keep walking and looking in the workshop. Give E exactly one meaning per context. Use works on foot outside the workshop, patch inside it and yaw in airborne rides. Offer and shed activate on foot in normal play. Preserve SPEC-25’s emergency shed route while seated through a dedicated **Pack** action on the pad list or J on keyboard. Never map it to airborne yaw. A shoulder still held after leaving the workshop or an airborne ride must be released before it can shed anything. Right trigger cuts on foot. While driving, east cuts and right stick click uses the selected fitting. Passengers retain view and exit. Right directional button opens a labelled list for remaining actions including finish, patrol, mount selection, HUD and daylight. List effective bindings in **Help → Controls**.

Display live input during remapping. Ignore stick drift below a radial 0.15 dead zone, rescale the remainder and allow separate look and steering adjustments. Provide independent axis inversion, sensitivity, stick swap, bearings toggle and optional press-again cancellation for sustained Use. Preserve the required valid hold duration and cancellation rules. No toggle may confirm reset or emergency shed. Offer swap or cancel for conflicts within overlapping contexts. Keep a recovery route to defaults by mouse, keyboard and pad. Show actual key labels after a layout change. A meaningful device press changes glyphs. Noise cannot steal focus.

#### Expedition shortcut trial · proposed in WLD-029

First let players inspect both hands, the worn case, and the actual rack or bench they are facing. Display gross kg, occupied cells, condition, who can move the article and why the next action might fail. An index can show a remote locker and its last known contents. Opening it still requires walking there.

Try four shortcuts on foot. Use 1–4 outside the workshop and recovery, or the pad action list. Bind an accessible hand or worn-case item from its inspection row. Show a ghost of the intended action first. Use performs the same reach, ownership, hand and support checks as direct interaction. A failed transfer leaves hands and case unchanged. Rebinding never moves the item. On drop, transfer, destruction or stale revision, dim the shortcut and show its last place until explicitly rebound. Clear stale references on world change. No automatic replacement by type.

Workshop number keys keep selecting shapes. In Expedition the preview also lists local available stock and missing pieces. Changing context consumes the edge. Test G then 3, workshop 3 and shortcut 3, remap conflicts, blocked grips, a friend unloading the same case, restore and unplugged controllers. Prototype after HAUL-003 and UXD-002 before committing to a permanent HUD. Compare missed actions and time to retrieve the same patch kit with and without shortcuts.

### 5.3 Settings and recovery

**Esc → Resume / Help / Settings / Recovery / Quit**. Add **Expeditions** for SPEC-06 worlds, **Play together** for shared play and **Field notes** for SPEC-98 discoveries as each becomes available. Hide Field notes during workshop focus. In shared play allow reading while stationary with the live-world warning. Route Quit and Save and leave through one exit coordinator. Escape closes one level and restores the invoking focus. Trap navigation inside a modal. Solo pauses. A shared valley continues with neutral inputs and a visible notice. Losing focus releases the pointer. Returning requires a deliberate resume. A click used to regain focus cannot place a block.

**Settings** groups Input, Display, Comfort, Sound and Language. Edit a working copy. Apply validates values and writes through the approved local settings path atomically, retaining the previous readable version. Cancel reverses preview changes. Keep **Esc then M** as the reduced motion shortcut. Reset one group independently. On write failure retain the previous file and identify unsaved choices. Preserve unreadable or newer preferences and offer safe defaults.

Enumerate attached displays and their usable modes. Preview windowed or fullscreen on the selected monitor. Keep a known-good mode until the player confirms within 15 seconds of unscaled UI time. Revert on timeout, focus loss, disconnection or next launch after interruption. Clamp a lost window onto the primary screen. Moving across monitors recomputes scale and pointer coordinates. Keep camera and HUD together.

**G** opens recovery for the named actor or ride. Preserve number shortcuts including **G then 3** for repair. Offer **G then 5** only in solo Playground. List everything the reset discards. Require a fresh Enter after release. On pad focus Cancel and require explicit selection of Reset. A failed or cancelled operation returns focus and explains what stayed unchanged.

### 5.4 Readability, motion and feedback

- **Contextual** shows current speed or pack reserve, seat role and one relevant action. **Minimal** keeps interactions and urgent warnings. **H** hides gameplay overlays and restores the last mode on a second press. Menus, connection failures and destructive confirmations remain accessible. Hold **Tab** for camera-relative bearings and nearby inscriptions. With SPEC-98 enabled, require 24 consecutive eligible ticks to copy writing. A toggled bearing overlay can stay visible after releasing the control. Copy progress ends on release, occlusion, focus change or leaving reach. Keep spoiler text local to its discovery.
- Prefer a blocked action over a tutorial and a current safety warning over an older notice. Use explicit ready, pending, blocked and confirmed shapes and text on the workshop ghost. Never rely on green versus red. Keep the centre, wheels and landing edge visible. Offer UI scales from 100% through 200%, opaque backing and larger focus outlines. Wrap before reducing text. Scroll long panels while keeping focused controls visible.
- Reduced motion removes shake, head bob, speed zoom and automatic reverse swing. Offer horizon stabilization, reduced flashes and independent vibration strength. Preserve collision avoidance and temporary safe views during ejection. Do not change aim or solver inputs when suppressing decorative motion.
- Provide master, engine, environment, effects and interface levels, mute on focus loss and mono output. Derive sound and optional rumble from confirmed events and actual contacts. Stop loops and motors on exit, pause, unplug or shutdown. Caption important sounds with direction, source and duration. Distinguish the Ribs calls, gap and reply visually without solving the sequence. Merge repeated contacts, preserve distinct beats and provide a quiet mix preview.
- Use stable string keys with named parameters, plural variants and locale-aware display units. Keep saves, command payloads and simulation in canonical units. Fall back through region, language and English. Test French decimal commas, long labels, accented player names, doubled pseudo-localized strings and right-to-left samples. Keep digits and glyphs ordered. Mirror navigation where appropriate and preserve physical bearing directions. Report unsupported glyphs before offering a language.

## 6. Public API and handoffs

No new public API is approved. Input resolves a named action and current glyph. App resolves an eligible target and requests the existing command. UI and audio consume confirmed state or a reason. Keep local bindings and translated text out of replication. Editor build code reads the same tracked scene and checked-in bake used in ordinary Play.

## 7. Edge cases and failure behaviour

| Exercise | Required result |
|---|---|
| Unplug while confirming a reset | Cancel capture, clear edges and keep edits. A second device can resume. |
| Open Help during a timed Use | Cancel the hold once. Nothing transfers on resume. |
| Remap E while airborne | Show the affected context. Workshop patch and on-foot Use remain distinct. |
| Join after a previously heard cue | No old sound, rumble or duplicate success notice |
| Change display or locale under a modal | Restore focus by action ID. Keep confirmation and cancellation visible. |
| Read-only profile or missing audio device | Launch with defaults or silent output. Controls and captions still work. |

## 8. Performance budget

Cache glyphs, layout and localized values until their inputs change. Pool transient cues. Compare normal driving against workshop, captions and largest-text layouts at the same resolution. Record layout time, allocations, peak voices, frame pacing and missing measurements under [the two-pass policy](../06-performance-budgets.md). Lost edges, clipped controls and resource leaks require correction.

## 9. Tasks

Runtime files live in [App/Drywake](../../Assets/Game/App/Drywake/) or [Input](../../Assets/Game/Input/). Add tests in the corresponding EditMode and PlayMode folders.

### UXD-001 — Define actions, settings and feedback ownership
- **Milestone:** M4
- **Tier:** frontier — input and storage contracts
- **Depends on:** WLD-023
- **Do:** Inventory every current action and focus context. Resolve ADR needs and define §4 records.
- **Files:** Assets/Game/Input/, DrywakePlayer, PilotHud, docs/decisions/
- **Acceptance criteria:** Every existing shortcut and its owner are accounted for. Unknown IDs cannot trigger gameplay.
- **Tests:** ActionCatalogueTests for duplicates, missing actions and defaults.

### UXD-002 — Drive and build using either device
- **Milestone:** M4
- **Tier:** frontier — context and timing
- **Depends on:** UXD-001, DVR-001
- **Do:** Implement §5.2 including rebinding, glyphs and hot swap.
- **Files:** PlaygroundActions, DrywakePlayer, PilotHud
- **Acceptance criteria:** Complete a seat transfer, build and repair with either device alone.
- **Tests:** DrywakeBindingTests cover drift, unplug, focus, zero to six ticks, E across all contexts and a held shoulder across dismount.

### UXD-003 — Make menus and preferences recoverable
- **Milestone:** M4
- **Tier:** frontier — destructive actions and rollback
- **Depends on:** UXD-002
- **Do:** Implement §5.3, version migration and display recovery.
- **Files:** PilotHud.cs, PilotHud.uxml, PilotHud.uss, DrywakePlayer
- **Acceptance criteria:** Restart retains confirmed settings. Interrupted display changes revert.
- **Tests:** SettingsRecoveryTests cover read-only, corruption, missing monitor and held confirmation.

### UXD-004 — Teach through the first drive
- **Milestone:** M4
- **Tier:** frontier — state-dependent prompts
- **Depends on:** UXD-003
- **Do:** Add first-use cards, replay and HUD modes.
- **Files:** PilotHud, WorkshopGhost
- **Acceptance criteria:** A passenger sees their role. Hidden HUD never traps recovery.
- **Tests:** FirstDriveTests for skipped lessons, blocked placement and target loss.

### UXD-005 — Make movement and sound adjustable
- **Milestone:** M4
- **Tier:** frontier — feedback timing
- **Depends on:** UXD-003
- **Do:** Implement motion options, mix, captions and vibration.
- **Files:** RigView, MotorAudio, ExpeditionSound, PilotHud
- **Acceptance criteria:** Ribs remains readable muted. Reduced motion preserves the ejection clearance.
- **Tests:** ComfortTests for replay, paused loops, mono and lost devices.

### UXD-006 — Reflow and localize the interface
- **Milestone:** M4
- **Tier:** frontier — layout and language boundaries
- **Depends on:** UXD-004, UXD-005
- **Do:** Externalize text and test §5.4 with the §11 display matrix.
- **Files:** PilotHud.*, Assets/Game/UI/Theme/, App text resources
- **Acceptance criteria:** Focus and full action descriptions remain reachable at maximum scale.
- **Tests:** LocaleLayoutTests cover missing keys, long words and bidirectional labels.

### UXD-007 — Observe unassisted play
- **Milestone:** M4
- **Tier:** frontier — evidence design
- **Depends on:** UXD-006
- **Do:** Run the §11 player study and reproduce each failure.
- **Files:** docs/QA-PLAYGROUND.md, tools/playtest/
- **Acceptance criteria:** Preserve observations, interventions and results after fixes separately.
- **Tests:** Fresh profiles on each device plus returning-player comparison.

### UXD-008 — Validate production desktop packages
- **Milestone:** M4
- **Tier:** frontier — build identity and installation
- **Depends on:** UXD-003, KEEP-005
- **Do:** Implement §11 package checks for both targets.
- **Files:** Assets/Game/Editor/Build/DrywakeBuild.cs, tools/build-drywake.sh, tools/package-windows.py
- **Acceptance criteria:** Clean installation, upgrade and rollback preserve compatible settings and worlds.
- **Tests:** Packaging fixtures for missing data, bad bake, stale output and identity changes.

### UXD-009 — Verify the exact players and document platform limits
- **Milestone:** M4
- **Tier:** frontier — integrated verification
- **Depends on:** UXD-007, UXD-008, PROG-006
- **Do:** Rebuild the integrated candidate, run §11 on both desktops and record the optional platform assessment.
- **Files:** docs/WINDOWS.md, docs/QA-PLAYGROUND.md, tools/verify-drywake.py
- **Acceptance criteria:** PROG can identify tested bytes, native results and remaining platform decisions.
- **Tests:** Clean launch, upgrade, focus, controller and offline routes in both packages.

## 10. Open questions

| # | Question | Default if unanswered | Decider |
|---|---|---|---|
| 1 | Which launch languages? | English with translation-ready resources and locale fixtures. Require native review for each additional language. | Owner |
| 2 | Where to distribute? | Prepare direct desktop packages privately. Decide storefronts and additional ports separately. | Owner |

## 11. References and native evidence

**Study.** Start new players on a clean profile without a briefing. Observe the balcony, boarding, first stop, dismount, build, blocked repair and return home. Record time to first control, missed prompts, accidental actions, interventions and what they repeat. Ask about comfort after the drive. Repeat with remaps, silent audio and reduced motion. Use consenting testers and anonymized notes.

**Displays.** Inspect 1280 × 720, 1280 × 800, 1920 × 1080, 3440 × 1440 and 1024 × 768 at default and maximum scale. Move between mixed-DPI displays and disconnect the secondary during preview. Verify cursor hit targets, focus, captions and safe margins. Pair HUD-on footage with [the approved comparisons](../design/wasteland/approved/README.md) on both platforms.

**Packages.** Follow [guarded tools](../08-tools.md) and [Windows extraction](../WINDOWS.md). Compile, run functional suites, build clean non-development players and audit packed assets separately. Archive logs before the next build. The builder currently uses a playtest identity. Require a deliberate production identifier and migration test on copies before switching. Verify version, architecture, included libraries, font licences, signature status and archive checksum. Preserve a rollback copy. Record unavailable signing or notarization as outstanding distribution work.

On each native machine without Unity, launch the extracted candidate from a path containing spaces and accents. Drive, change settings, relaunch offline, inspect shaders and logs, install over a previous test profile and roll back using a preserved copy. Keep screenshots and failures with the exact package. Never require disabling platform protections.

**Optional branches.** Before a store submission compare sandbox paths, entitlement, offline launch, overlays, patch rollback and support burden. For a new device test actual input, memory and graphics. A browser investigation starts with a separate Unity feasibility task covering package compatibility, threading, storage, loading size and shader parity. Keep the old web prototype frozen. Record a stop decision if the ordinary valley cannot run. Publishing needs separate authorization.
