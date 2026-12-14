# Drywake handoff

**14 December 2026.** Drywake is the game on main under [ADR-0129](decisions/ADR-0129-drywake-main.md). The old space application, its task queues and the earlier Astra handoff are historical. Its last published main revision was `a7e3b4a4`. Keep local topic checkouts intact, including any unrelated performance work. From an existing checkout verify the branch and dirty files before acting.

## WLD-046 · The living Molter

The Mac player in `Builds/Unity/Drywake.app` and the live preview include `8dda0ef5`. Press **4** on foot, walk the six shells and wait after the amber offering. Frank wants the original first arch against open sky. Keep the first four clear of rock. The last two lead into the illuminated chamber. [Native views](design/wasteland/playground/README.md#wld-046--the-shell-passage) · [Checks](QA-PLAYGROUND.md#wld-039--market-walk) · [Capture](08-tools.md#export-the-illustrated-guide).

Keep the ledges in `molter_grotto.shelf` and `MarketWalk.MolterCave` together. The static museum gets the Diver position separately from the animal’s attention, so entering the first shell can light it before the Molter greets you. The whole market still uses one packed model. The trading props and delicate growths are visual only. Mac verified. Windows remains untested for this pass.

## WLD-045 · Tideglass in the market

The local Mac player at `Builds/Unity/Drywake.app` and its walkaround build include `c553093c`. Press **4** and follow the archway to the counter. Pause as the crown opens and move to either side. [Player views](design/wasteland/playground/README.md#wld-045--tideglass) · [Reproduce the walk](08-tools.md#export-the-illustrated-guide) · [Rig](../Assets/Game/App/Drywake/MolterRig.cs). The Diver is the gaze target. The camera changes the hue of the veins. The field guide keeps its earlier illustrated gaze study. No trading or individual item collision. Mac verified. Windows remains untested for this change.

## WLD-044 · Molter light studies

Frank picked **Tideglass** in the [three-pattern study](../ArtSource/Wasteland/studies/molter_light.py). Run `python3 tools/drywake-molter.py` on Mac to rebuild the local interactive comparison. This review left the player and the field guide at WLD-043.

## WLD-043 · The Molter

The previous market at `871b1dde` introduced the polished sculpt. Press **4** on foot outside the workshop. Follow the six earlier shells to the blue seed in his claw. [Player views and checks](design/wasteland/playground/README.md#wld-043--the-molter) · [Responsive concept](design/wasteland/field-guide/index.html#molter) · [Source](../ArtSource/Wasteland/studies/molter.py). Keep the full market export and the field guide views together when changing the model.

## WLD-042 · Modeling guidance

Use the [illustrated modeling standard](design/DESIGN-GUIDE.md#modeling-monsters-and-other-subjects) for monsters and other models. Start from the [shape helpers and working recipes](../ArtSource/Wasteland/PREVIZ.md#shape-a-living-surface). Review the silhouette, the action at Diver height and the reachable reverse side. Keep the WLD-041 Forge reveal captures private.

## WLD-041 · Inside Forge

The local Mac player at `Builds/Unity/Drywake.app` includes `6c863ddf`. Press **L** outside the workshop, take Lantern with **F**, dive with **Q** and follow the lamps. Leave the seat with **F** and swim the bend with **Shift**. Let the bite open, pass through and look back. Four lost travellers and twelve finds hang among the remains of previous meals. Swim beneath the wrecks and take individual finds with **F**. Follow the turquoise tips back and wait by the teeth.

Keep the [model export](08-tools.md#shared-models) in its closed pose. The jaw follows `Forge.cs` and the lining samples its collision columns. Only the compact core of each wreck blocks passage. Fine tendrils, bones, bodies and free gear are visual. See the [manual route](QA-PLAYGROUND.md#sounding-lake) and [scripted recording](../tools/playtest/README.md#sounding-lake). The final Mac state and private captures are in `Logs/forge041/day` and `Logs/forge041/night`. Day and night both passed the full recovery and return. A fresh human swim and Windows check remain open. Keep the reveal out of public media.

## WLD-040 · Live Unity walkaround

For a static size check, run `tools/try --walk market` or `tools/try bobbin inverted --walk` in the background. [Setup and controls](08-tools.md#live-unity-walkaround) · [Measured comparison and native images](design/wasteland/playground/README.md#wld-040--live-model-changes). The local walkaround build at `Builds/Unity/Walk/Drywake.app` is from `27eca397`. Use the regular build for the new lake. On another Mac build the walk player once with the guarded `tools/build-drywake.sh --walk`. Save a recipe to update it in place. Keep new art outside Assets until promotion. The preview shortcut and reader are local to this workflow. The regular game still uses the packed market. Windows authoring remains unverified.

## WLD-039 · Market walk

Walk south from the Switchyard or use **1–8** on foot outside the workshop to visit the eight traders. The arrivals face each counter. The Tenant’s ramp, the Appraiser’s descending bridge, the Molter’s six shells and Double Take’s stairs are walkable. Use V for helmet view and R to return home. The [shared import](08-tools.md#export-the-illustrated-guide) places the art against simple voxel supports. The walk tests scale. Only stop four has in-game gaze tracking. The stands have no commerce or destructible detailing.

## WLD-038 · Pilots and traders

[Compare the Diver, Jackal, Kestrel and Brine](design/wasteland/field-guide/index.html#content) in motion and in the same seat. Keep the Diver as the all-rounder. Compare the other three across one flooded cut with dry, airborne and submerged routes. Each can fly, swim and drive in the proposal.

[Four new markets](design/wasteland/field-guide/index.html#market) pair a close encounter with the view from outside. The Inverted hangs under an island, the Tenant occupies a walking ruin, the Appraiser weighs your car and the Molter trades inside its old shells. [The original four](design/wasteland/field-guide/index.html#returning) remain available. Move the pointer across a counter or use Walk to see the trader follow the Diver. Click a view to enlarge it. [Rebuild the studies](08-tools.md#export-the-illustrated-guide) in the same review. The interactive poses belong to the guide. Unity has the eight static stalls and the solo Diver.

Follow the [design guide](design/DESIGN-GUIDE.md#material-and-form). The current hideout is the Switchyard and block 17 is the Jump jet. Its fitting, mass and thrust are unchanged. Keep earlier captures and decisions as historical evidence.

## WLD-036 · Mechanics review

Read [the revised guide](design/wasteland/field-guide/index.html) before using older proposals. The [inventory](design/wasteland/field-guide/index.html#inventory), [control examples](design/wasteland/field-guide/index.html#body), characters and merchant options are review material. The game still has the solo palette, current driver assist and current recharge behaviour. A broader empty-cab target and recovery after full depletion at 20% are requested fixes.

Keep physical hauling, rack handling, towing, fixed home upgrades, suit swaps and friend-only pack editing out of the plan. The owner wants inventory, a separate hotbar, four self-managed pack slots, relics, the Diver alongside three traversal specialists and a free-built home. Hold crew, reputation and campaign assumptions until the world and loop are decided. Keep the same private review path and original notes. [Export and comment instructions](08-tools.md#export-the-illustrated-guide).

## Start after KIT-013

**[Authoring tools](specs/SPEC-82-authoring-tools.md) phases 1–3 are available.** Use the [modeling guide](../ArtSource/Wasteland/PREVIZ.md) for pose sheets and fitting studies and [native trials](08-tools.md#disposable-unity-trials) for actual contact, motion and outlets. The fixtures run in PlayMode. WLD-039 also uses the importer for a temporary scale walk.

For a first edit, try `tools/try keel_wheel guard=-1,0 --vehicle keel --check`. The lowered lip intersects the tyre, the stock one clears the samples. Then close the Mac Editor and run `tools/try keel_wheel --vehicle keel` in the background. The command guards the Editor. Keep all C# frozen until it exits. Replay the printed run’s `turn.json` locally. A changed model or source must reject the old trace. See the [measurement limits](../ArtSource/Wasteland/PREVIZ.md#repeat-the-authoring-comparison) before claiming an authoring speedup.

For a site, [probe the crossing](08-tools.md#cut-a-test-crossing), inspect the raised lane and the underpass and run the scripted returns in Unity. For a full tool check follow [the four examples](../ArtSource/Wasteland/PREVIZ.md#repeat-the-four-trials). `--then` shares a single Editor launch. Each study still gets fresh models and its own output directory. Player features remain under scope review. Reconcile Frank’s feedback before adopting a proposed game task.

## Working baseline from WLD-034

For new art start with [tools/pv](../ArtSource/Wasteland/PREVIZ.md#short-feedback-loop). Python with NumPy builds one set of surfaces for local Metal previews and [Unity transfer](../ArtSource/Wasteland/PREVIZ.md#send-a-subject-to-unity). No Blender or Swarm step on Mac. Use a short watch, inspect a compact sheet early and check contact and finish at full size. [The timings](08-tools.md#editing-the-model) separate generation from inspection.

Mark rigid parts, hinges and sockets in the source. Try `tools/pv bobbin --variant 2 --views 1 --unity Logs/bobbin.dwmodel` under the guard. Keep exploratory files outside Assets. Unity imports a selected model as a hierarchy with the game's surface shader. Keep gameplay in a wrapping prefab. Block definitions, collision, breakage and animation are separate work. Normal builds still use the tracked Art.bytes. Rebuilding the whole library is a separate explicit `--bake`.

Bobbin, a Selvage plant and the Counterweight mechanism were temporarily staged in Unity Play Mode. See `~/Documents/Drywake/Shared art WLD-034` for Metal studies and the labelled Unity captures. They remain studies. The stock art, playable content and last playable build are unchanged. The older Blender-assisted previews are in `~/Documents/Drywake/Selvage WLD-033`.

## Retained WLD-032 evidence

[Run the modeling pilot](../ArtSource/Wasteland/PREVIZ.md#run-a-shot) for a quick concept. Use `--recipe crimp`, `choir` or `umbilical` in the [existing runner](../ArtSource/Wasteland/r2/run.py). Create a Python helper or emit vertices when stock parts fall short. One command can share a subject across three views. The original 768 × 450 route remains available for comparison.

The three Orison concepts are proposals only. The local comparison and edit timings are in `~/Documents/Drywake/Orison WLD-032/Orison.html`. Use `python3 tools/review_pages.py notes orison` for comments. No Unity content or scope changes.

## WLD-030 review tools

Local main includes `3d7b1ea2`. The current [field guide](design/wasteland/field-guide/index.html) is for cutting scope and revising the loop. All existing Playground content is testing material. Avoid inferring approval from task readiness. Use `python3 tools/review_pages.py notes guide` for Frank’s pinned comments and `notes renderer` for the separate rendering study. Keep sidecars and registered HTML private. The [instructions](08-tools.md#comments-on-private-html) cover offline recovery and new review pages. On Frank’s Mac, `~/Documents/Drywake/Open review guide.command` restarts the listener and opens the guide.

For review use [small previews](08-tools.md#preview-budgets). Keep routine QA internal. Show one to three inspected stills for significant visual changes. Use a short continuous example to judge motion. The WLD-030 build at `Builds/Unity/Drywake.app` supports selectable proof sizes and 15 fps. No changes to ordinary gameplay. The previous Swarm exploration is historical. Keep Unity local. The [C++ study](08-tools.md#lightweight-rendering-experiment) is a private benchmark, and a production renderer decision is still open.

## Retained WLD-029 evidence

Prior WLD-029 evidence and the current [mechanics review](design/wasteland/field-guide/index.html) are in `~/Documents/Drywake/Field Guide WLD-029`. Keep the original filename for annotation continuity. Use the ledger for task status.

Player code `152708ce` sets a single full-input 7.5 m/s dry pace, removes the elevated held-jump assist and favours a clear local driver on an empty ride. Preserve normal steps, jump, flight and both wet and vehicle thrust. Check [the route](QA-PLAYGROUND.md#wld-029--movement-and-seats) in both views. This candidate passed automated Mac checks. Manual feel and Windows coverage for these changes remain open.

Expedition remains an earlier proposal. The existing Forge pickup uses F. WLD-036 supersedes the physical inventory shortcut trial.

## Retained WLD-028 evidence

The solo Playground now includes [Sounding Lake](../README.md#sounding-lake), north of the outside lap. Ten machines remain in the Switchyard. Press **L** outside build mode for Lantern, the amphibious eleventh, or travel north on foot or wheels. Keep the ending out of previews. Run the [native dive](../tools/playtest/README.md#sounding-lake) and [manual route](QA-PLAYGROUND.md#sounding-lake) when changing water, controls, fog, materials or post-processing. Hold **Shift** underwater for thrust on Lantern or the Diver. The lake uses the river’s lighting and palette with independent waves. Keep the wet optical distance shared by the fog and line passes, and the physics waterline fixed.

WLD-028 kept the native encounter after the [early Blender studies](../ArtSource/Wasteland/sounding/README.md). WLD-041 replaced that first mesh. Forge sleeps in the lower vault. The jaw opens on approach and closes once the Diver clears the lip. The return path follows the paired blue lights. Keep the mouth, camera, vehicle and swimmer queries on the same stepped cross sections in `Forge.cs`. The cave remains excavatable. WLD-041 replaces the shelf supports with compact wreck collision. Decorative anatomy and the remains around each wreck have no separate contact. The creature has no excavation or damage model. A full tide simulation is still outside this slice.

Four lost travellers carry twelve session finds. F takes one item at a time. Pressure cells affect underwater pack thrust. Vehicle paint IDs 4 through 7 are separate from the three dry wreck lockers. C cycles all unlocked finishes while driving. The Tab display switches to salvage and return bearings inside. Keep the ordinary slipway route and the new `-drywakeSwallow` round trip in lake QA.

The earlier verified Mac copy and private chapter player `Inside.html` are in `~/Documents/Drywake/Inside Forge WLD-028`. The scripted Mac run covers boarding, ejection, all twelve finds and exit in two lighting conditions. Still check free navigation, retreat and reversing with a human at the controls, audio on hardware and a fresh Windows build. Do not treat the earlier PC play report as coverage for the lake.

Frank accepted the current art and mechanics after about one hour of play. Frank also reports Daniel played successfully on PC for about an hour. These reports close WLD-010, WLD-012 and WLD-019. The build revision of those two sessions is unspecified. Preserve [the solo regression route](QA-PLAYGROUND.md). WLD-021 retains its separate route observations.

Read [Beyond the playground](POST-MVP.md) and the [roadmap](ROADMAP.md) before selecting a new task. WLD-023 and WLD-024 are planning only. The [living ocean](specs/SPEC-36-living-ocean.md) adds amphibious workshop parts, swimming, a functioning ecosystem and an underwater journey. Preserve shallow brine handling. Begin TIDE-001 after WILD-004. TIDE-004 covers the full ocean shore-to-shore drive. No new gameplay, assets, save format, authority or networking has shipped with these documents. The WLD-022 Blender study remains on its own local branch. No companion or new world has been selected.

## Where things stand

- WLD-021 adds three journeys to the ordinary valley. Hold **Tab** for approach bearings and local inscriptions. The Mac checkpoint is `Builds/Unity/Crossings/Drywake.app` from cd727a29. The local Windows package is `Drywake-Crossings-Windows-x64.zip`. The [field guide](design/wasteland/crossings/index.html) pairs the player with Blender concepts. Read the [run record](design/wasteland/crossings/README.md) for the source and evidence. Use the [native capture recipe](../tools/playtest/README.md#inland-sea) and [manual drive](QA-PLAYGROUND.md#inland-sea) for implementation review. The saltbacks are distant animated sightings. Crossing damage, open passages and the restored intake live in the current session.

- For Daniel and other Windows users, follow [Windows setup](WINDOWS.md). A pull provides Editor Play and **Game → Drywake → Build Windows x64**. Share a verified ZIP separately. Daniel’s drive confirms one PC experience. Test future Windows candidates on Windows as well.


- Start in [Drywake.unity](../Assets/Game/Scenes/Drywake.unity) as the Diver above ten machines. Summit VI is the earlier Apple Silicon baseline for comparing the driving and patrol routes. Use the [controls](../README.md) and [native run record](design/wasteland/playground/README.md) for the actual evidence and reproduction details. Builds are local. A fresh checkout needs Git LFS and the [documented build](08-tools.md#4-build-and-prove-the-mac-player).
- The single driver, session workshop, support-aware parking and recovery remain intact. Ballast, Kite and Splinter have working fittings. Drive outside, face open ground and tap T for a patrol. The encounter is optional. The three vehicle starts in the film are staged. There is no heist, save progression or multiplayer session.
- [SPEC-94](specs/SPEC-94-wasteland.md) describes the playable baseline. Read the [ledger](LEDGER.md) KIT rows and most recent log before claiming a task. Follow the [roadmap](ROADMAP.md) for current priority. Prior ship milestones do not select the next task.

## Proposed game work after the tools

When play scope resumes, the proposed first design and fixture tasks are RIG-001, DUO-001 and UXD-001. The first playable checkpoint is RIG-003, a driveable vehicle built from empty rails. Review actor and item identity before adding a second driver. Follow the [future field test](QA-EXPEDITION.md) as increments land.

## Working agreement

Read [AGENTS](../AGENTS.md) and [the index](README.md). The lead coordinates at least two subagents and one Editor schedule. Guard all long jobs, tests and builds in the background. No C# changes during Editor runs. [Testing](05-testing.md) sets the evidence standard. [Tools](08-tools.md) supplies commands and known limits. Present playable builds, short native footage and reproducible checks to Frank. Log significant decisions and keep this page short. Commit locally. Frank authorized publishing these three journeys to main. Future pushes need their own go-ahead.
