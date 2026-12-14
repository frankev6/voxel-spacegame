# Drywake art direction

[Open the six approved originals and sunset film](wasteland/approved/README.md) before visual work. The linked settings and Blender scenes define the cameras, lights, materials and output. [SPEC-94 §5.4](../specs/SPEC-94-wasteland.md#54-the-environment-must-feel-finished-at-walking-speed-and-at-full-throttle) defines playable acceptance. The prior NOCTURNE guide is preserved at `a7e3b4a4:docs/design/DESIGN-GUIDE.md`.

Start new shapes in the [shared Python recipe](../../ArtSource/Wasteland/PREVIZ.md#short-feedback-loop) and preview on Metal. Mark moving pieces and attachment points there for [Unity import](../../ArtSource/Wasteland/PREVIZ.md#send-a-subject-to-unity). Review [rig motion](../../ArtSource/Wasteland/PREVIZ.md#move-a-rig) locally and check contact, damage and effects in a [disposable Unity trial](../08-tools.md#disposable-unity-trials). Keep the original Blender files to reproduce the approved plates. New work needs no Blender installation on Mac.

## Material and form

**No bells.**

For a playable character, draw the body moving and sitting in the same stock seat as the others. Show where the limbs go, how the pilot reaches the controls and where the jetpack sits in both poses. All can fly. Make each silhouette and its strongest way of getting around legible without a colour key.

For [alien merchants](wasteland/field-guide/index.html#market), start with how the organism lives. Let its anatomy shape the building, the way it handles stock and how it notices a customer. The Molter keeps goods in the sockets of its shed shells. The Many can follow one visitor from hundreds of seats. Show the whole destination and the view at the counter. Keep a human-sized customer in frame. Walk them left and right and check that the gaze follows down to their height.

Read the build at three distances. From a ridge identify the vehicle by stance, wheelbase and negative space. From the seat distinguish tread, steel, plates, fittings and damage. On foot see enamel rubbed off an edge, a latch, dark seams and grain in rock. Heavy Foundry plates and open blue-steel Trestle share an integer grid. No Moult kit. The workshop shows the actual part and orientation. Keep detail attached to its moving part.

Use the workbook’s original scarlet FF4019, markings FFF0BC, suit FFEBBC, trim 4C93A4, steel 78A3BB, tyres 303144 and visor 50FFFF. Decode authored colour once. Trace pigment and surface IDs through the [bake](../../ArtSource/Wasteland/r2/geometry.py), Art.bytes, ModelLibrary and Ochre. Preserve wear, paint and emissive identity after a seat change, impact and repair.

## Light and motion

Keep one continuous clock. Warm sun, cool occlusion and blue sky give way to long shadows, apricot air and violet overhead. At night separate cobalt terrain from readable hardware with cyan rim light and warm local pools. Protect emission from contour ink. Look for contact shade beneath the vehicle, fine seams, controlled strong outlines, restrained halftone and minimal night dither. Inspect the same moving subject through both transitions.

Build cliffs, caves and structures from layered, breakable material. Make sand read as wind-shaped ground with ripples, grain, changing highlights, tracks and a crest the suspension can follow. Check grass, wet reflection, shadows and particles while crossing at speed. Exhaust grows and decays, with a hot blue throat, a broad turbulent gold and orange body and drifting sparks. Keep the sight, warning and road legible together.

## Proof and provenance

For a reference parity pass, compare the two native cameras side by side with all three reference times at 2048 × 1200. Vertical fields of view are 29.6841° parked and 48.3414° chase. Check a normal HUD-on drive too. Record framing, lighting and surface differences, correct and recapture. Link the full-size originals, native comparison, video and remaining gaps in the [run record](wasteland/playground/README.md). Label Metal concept renders, staged Unity checks and actual player captures separately.

Use original procedural art, owned material and SIL OFL 1.1 fonts. No third-party copyrighted art. Each AI-generated asset requires Frank’s prior approval. Keep source, reproducible bake instructions, Unity metadata and LFS objects together.
