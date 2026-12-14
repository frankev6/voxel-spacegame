# Drywake art direction

[Open the six approved originals and sunset film](wasteland/approved/README.md) before visual work. The linked settings and Blender scenes define the cameras, lights, materials and output. [SPEC-94 §5.4](../specs/SPEC-94-wasteland.md#54-the-environment-must-feel-finished-at-walking-speed-and-at-full-throttle) defines playable acceptance. The prior NOCTURNE guide is preserved at `a7e3b4a4:docs/design/DESIGN-GUIDE.md`.

Start new shapes in the [shared Python recipe](../../ArtSource/Wasteland/PREVIZ.md#short-feedback-loop) and preview on Metal. Mark moving pieces and attachment points there for [Unity import](../../ArtSource/Wasteland/PREVIZ.md#send-a-subject-to-unity). Review [rig motion](../../ArtSource/Wasteland/PREVIZ.md#move-a-rig) locally and check contact, damage and effects in a [disposable Unity trial](../08-tools.md#disposable-unity-trials). Keep the original Blender files to reproduce the approved plates. New work needs no Blender installation on Mac.

## Modeling monsters and other subjects

**Use the WLD-041 Forge and the four merchants below as the standard of finish** for monsters, wildlife, companions, pilots, props and machines. Study how they are built. Give each new subject its own silhouette, materials and behaviour. The [approved plates](wasteland/approved/README.md) still govern colour, light and ink. Playground subjects remain studies.

### Start with what it does

Describe the action a player can see. How does the animal sense a visitor, shift its weight or feed? Where does a machine carry its load, pivot or take wear? Let that answer determine the big shapes. A change of species should still be obvious in silhouette with all lights off. Try a different posture, support, sensory organ or method of moving before changing colours or adding horns.

| The Inverted | The Tenant |
|---|---|
| ![Pleated membranes curve around a descending row of lenses](wasteland/field-guide/img/inverted.jpg) | ![Muscle threads through the stall above illuminated slit organs](wasteland/field-guide/img/tenant.jpg) |
| [See the whole island](wasteland/field-guide/img/inverted-wide.jpg) · [Study `membrane`](../../ArtSource/Wasteland/studies/inverted.py). One folded surface carries the rim, vessels and lights. They follow the same curve as the organ opens. | [See the whole arcade](wasteland/field-guide/img/tenant-wide.jpg) · [Study `aperture`](../../ArtSource/Wasteland/studies/tenant.py). Layered lips frame a dark cavity. A narrow core shifts inside it to show attention. |
| **The Appraiser** | **The Molter** |
| ![A curved span of separated bones hangs beside suspended cargo](wasteland/field-guide/img/appraiser.jpg) | ![Feeding limbs reach out from under overlapping mineral plates](wasteland/field-guide/img/molter.jpg) |
| [See the whole well](wasteland/field-guide/img/appraiser-wide.jpg) · [Study `anatomy`](../../ArtSource/Wasteland/studies/appraiser.py). Gaps between the bones show the same force that suspends the goods. Filling the gaps would lose the idea. | [See the whole museum](wasteland/field-guide/img/molter-wide.jpg) · [Study `feeder`](../../ArtSource/Wasteland/studies/molter.py). Overlap plates on a flexible core. Change their width and angle as the limb bends and narrows. |

These are concept views. The [market walk](../QA-PLAYGROUND.md#wld-039--market-walk) uses static poses. For an articulated example, inspect [Forge in the player](../QA-PLAYGROUND.md#sounding-lake) privately.

### Build from the silhouette inward

1. **At a distance**, establish the weight, gesture and gaps between major forms. Put a Diver or a familiar fitting beside the subject for scale. Check a second angle. If the face disappears when a bright eye goes dark, shape the brow, socket and surrounding mass first.
2. **On approach**, shape the transitions. Sweep a changing cross section from root to tip. Show where a tendon pulls, a soft fold disappears under a plate, or a bracket seats against its mount. Vary spacing and thickness with load, growth or damage. If the result looks like a row of identical slabs, tubes or spikes, redraw the mass that carries them and vary how they grow from it.
3. **Within reach**, concentrate detail where the player looks or touches. Give a lip thickness, a tooth a root, a wheel recessed tread and a used latch a polished edge. Leave quieter surfaces around these details. Let material change along the form, from a dark wet root through a mineral band to a pale worn tip. Keep wear and seams attached as the part moves. A busy texture cannot fix a flat profile.
4. **Behind and inside**, finish every surface the player can reach. [Forge’s jaws](../../ArtSource/Wasteland/studies/forge_maw.py) have a second face seen on the return swim. The [lining](../../Assets/Game/App/Drywake/LakeView.Gullet.cs) follows the playable cavity. [Swallowed gear and travellers](../../Assets/Game/App/Drywake/LakeView.Wrecks.cs) catch in folds and strands. Use the anatomy to explain the route and where things collect. Reject arbitrary platforms, display shelves and invisible supports inside an animal.

**Keep voxel construction readable.** The grid defines occupancy, placement and breakage for built objects. A part can have a sculpted shell, a curved hose or a rolled rim while the player can still judge which cells it fills, which way it faces and how far it swings. When a block breaks away, remove its trim and expose the cut. For living forms, use continuous tissue, articulated plates and deliberate edges where the anatomy calls for them. Avoid a stack of boxes, toy proportions and broad low-poly facets on finished subjects.

### Review the model

Check the small silhouette, the interaction at player height and the least flattering reachable angle. For moving work compare rest, the widest pose and the return. Watch for disconnected joints, sliding detail, a disappearing back face or a gap the player cannot actually pass through. Rework the underlying shape when the action only reads with glow, captions or a staged camera. Use the [short preview loop](../../ArtSource/Wasteland/PREVIZ.md#short-feedback-loop) while authoring and the ordinary Unity camera for playable acceptance. Keep Forge reveal images private.

## Material and form

**No bells.**

For a playable character, draw the body moving and sitting in the same stock seat as the others. Show where the limbs go, how the pilot reaches the controls and where the jetpack sits in both poses. All can fly. Make each silhouette and its strongest way of getting around legible without a colour key.

For [alien merchants](wasteland/field-guide/index.html#market), start with how the organism lives. Let its anatomy shape the building, the way it handles stock and how it notices a customer. The Molter keeps goods in the sockets of its shed shells. The Inverted lowers goods on cables from an island. Show the whole destination and the view at the counter. Keep a human-sized customer in frame. In a responsive study, move the customer left and right and check that the gaze follows down to their height.

Read the build at three distances. From a ridge identify the vehicle by stance, wheelbase and negative space. From the seat distinguish tread, steel, plates, fittings and damage. On foot see enamel rubbed off an edge, a latch, dark seams and grain in rock. Heavy Foundry plates and open blue-steel Trestle share an integer grid. No Moult kit. The workshop shows the actual part and orientation. Keep detail attached to its moving part.

Use the workbook’s original scarlet FF4019, markings FFF0BC, suit FFEBBC, trim 4C93A4, steel 78A3BB, tyres 303144 and visor 50FFFF. Decode authored colour once. Trace pigment and surface IDs through the [bake](../../ArtSource/Wasteland/r2/geometry.py), Art.bytes, ModelLibrary and Ochre. Preserve wear, paint and emissive identity after a seat change, impact and repair.

## Light and motion

Keep one continuous clock. Warm sun, cool occlusion and blue sky give way to long shadows, apricot air and violet overhead. At night separate cobalt terrain from readable hardware with cyan rim light and warm local pools. Protect emission from contour ink. Look for contact shade beneath the vehicle, fine seams, controlled strong outlines, restrained halftone and minimal night dither. Inspect the same moving subject through both transitions.

Build cliffs, caves and structures from layered, breakable material. Make sand read as wind-shaped ground with ripples, grain, changing highlights, tracks and a crest the suspension can follow. Check grass, wet reflection, shadows and particles while crossing at speed. Exhaust grows and decays, with a hot blue throat, a broad turbulent gold and orange body and drifting sparks. Keep the sight, warning and road legible together.

## Proof and provenance

For a reference parity pass, compare the two native cameras side by side with all three reference times at 2048 × 1200. Vertical fields of view are 29.6841° parked and 48.3414° chase. Check a normal HUD-on drive too. Record framing, lighting and surface differences, correct and recapture. Link the full-size originals, native comparison, video and remaining gaps in the [run record](wasteland/playground/README.md). Label Metal concept renders, staged Unity checks and actual player captures separately.

Use original procedural art, owned material and SIL OFL 1.1 fonts. No third-party copyrighted art. Each AI-generated asset requires Frank’s prior approval. Keep source, reproducible bake instructions, Unity metadata and LFS objects together.
