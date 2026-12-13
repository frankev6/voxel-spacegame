# Drywake handoff

**13 December 2026.** Drywake is the game on main under [ADR-0129](decisions/ADR-0129-drywake-main.md). The old space application, its task queues and the earlier Astra handoff are historical. Its last published main revision was `a7e3b4a4`. Keep local topic checkouts intact, including any unrelated performance work. From an existing checkout verify the branch and dirty files before acting.

## Start after WLD-027

The solo Playground now includes [Sounding Lake](../README.md#sounding-lake), north of the outside lap. Ten machines remain in the Belfry. Press **L** outside build mode for Lantern, the amphibious eleventh, or travel north on foot or wheels. Keep the ending out of previews. Run the [native dive](../tools/playtest/README.md#sounding-lake) and [manual route](QA-PLAYGROUND.md#sounding-lake) when changing water, controls, fog, materials or post-processing. Hold **Shift** underwater for thrust on Lantern or the Diver. The lake uses the river’s lighting and palette with independent waves. Keep the wet optical distance shared by the fog and line passes, and the physics waterline fixed.

The Mac build is `Builds/Unity/Drywake.app` on the WLD-027 checkout. The verified copy, `Compare.html`, private clips and Blender scenes are in `~/Documents/Drywake/Forge WLD-027`. Frank chose Forge as the encounter. The current native model is temporary. Its slab construction missed the brief. Use [the new structural studies](../ArtSource/Wasteland/sounding/README.md) and ledger 519. Wait for the anatomy choice before porting it. Preserve the Diver’s rounded edges, socket depth, continuous tusks, and the approach through dark red water with a low pulse. Start future shape options in Blender. Keep the chamber private. Day, dusk and night drives were scripted. Physical input, listening on hardware and Windows replay remain open on this revision. The longer ocean plan remains open. This slice has free breathing, session-only modifications and local fauna presentation.

Frank accepted the current art and mechanics after about one hour of play. Frank also reports Daniel played successfully on PC for about an hour. These reports close WLD-010, WLD-012 and WLD-019. The build revision of those two sessions is unspecified. Preserve [the solo regression route](QA-PLAYGROUND.md). WLD-021 retains its separate route observations.

Read [Beyond the playground](POST-MVP.md) and the [roadmap](ROADMAP.md) before selecting a new task. WLD-023 and WLD-024 are planning only. The [living ocean](specs/SPEC-36-living-ocean.md) adds amphibious workshop parts, swimming, a functioning ecosystem and an underwater journey. Preserve shallow brine handling. Begin TIDE-001 after WILD-004. TIDE-004 covers the full ocean shore-to-shore drive. No new gameplay, assets, save format, authority or networking has shipped with these documents. The WLD-022 Blender study remains on its own local branch. No companion or new world has been selected.

## Where things stand

- WLD-021 adds three journeys to the ordinary valley. Hold **Tab** for approach bearings and local inscriptions. The Mac checkpoint is `Builds/Unity/Crossings/Drywake.app` from cd727a29. The local Windows package is `Drywake-Crossings-Windows-x64.zip`. The [field guide](design/wasteland/crossings/index.html) pairs the player with Blender concepts. Read the [run record](design/wasteland/crossings/README.md) for the source and evidence. Use the [native capture recipe](../tools/playtest/README.md#inland-sea) and [manual drive](QA-PLAYGROUND.md#inland-sea) for implementation review. The saltbacks are distant animated sightings. Crossing damage, open passages and the restored intake live in the current session.

- For Daniel and other Windows users, follow [Windows setup](WINDOWS.md). A pull provides Editor Play and **Game → Drywake → Build Windows x64**. Share a verified ZIP separately. Daniel’s drive confirms one PC experience. Test future Windows candidates on Windows as well.


- Start in [Drywake.unity](../Assets/Game/Scenes/Drywake.unity) as the Diver above ten machines. Summit VI is the earlier Apple Silicon baseline for comparing the driving and patrol routes. Use the [controls](../README.md) and [native run record](design/wasteland/playground/README.md) for the actual evidence and reproduction details. Builds are local. A fresh checkout needs Git LFS and the [documented build](08-tools.md#4-build-and-prove-the-mac-player).
- The single driver, session workshop, support-aware parking and recovery remain intact. Ballast, Kite and Splinter have working fittings. Drive outside, face open ground and tap T for a patrol. The encounter is optional. The three vehicle starts in the film are staged. There is no heist, save progression or multiplayer session.
- [SPEC-94](specs/SPEC-94-wasteland.md) is the active scope. Read the [ledger](LEDGER.md) WLD rows and most recent log before claiming a task. Use the post-MVP guide for new work. Prior ship milestones do not select the next task.

## Next

Start RIG-001, DUO-001 and UXD-001 as coordinated design and fixture tasks. The first playable checkpoint is RIG-003, a driveable vehicle built from empty rails. Review actor and item identity before adding a second driver. Follow the [future field test](QA-EXPEDITION.md) as increments land.

## Working agreement

Read [AGENTS](../AGENTS.md) and [the index](README.md). The lead coordinates at least two subagents and one Editor schedule. Guard all long jobs, tests and builds in the background. No C# changes during Editor runs. [Testing](05-testing.md) sets the evidence standard. [Tools](08-tools.md) supplies commands and known limits. Present playable builds, short native footage and reproducible checks to Frank. Log significant decisions and keep this page short. Commit locally. Frank authorized publishing these three journeys to main. Future pushes need their own go-ahead.
