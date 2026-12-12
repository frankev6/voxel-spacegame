# Handoff: start here if you're continuing the work

**Drywake checkout · December 12.** Launch `Builds/Unity/Summit4/Drywake.app` for the latest verified playground. Work on `task/WLD-001-wasteland-buggies` follows [SPEC-94](specs/SPEC-94-wasteland.md) and the [playground run record](design/wasteland/playground/README.md). The ship and performance notes below are history for the separate space game. Frank wants at least two subagents working with the lead. Use Unity, background all Editor jobs and freeze C# across the team during them. Commit locally only.

**Active correction (2026-11-06):** Frank rejected closing the performance goal on subsystem benchmarks. TST-011 resumes actual average FPS and end-to-end game loading optimization; the previous round's measured gains remain valid, but the requested integrated outcome is not complete.

**Status: living.** Read this first, then [AGENTS.md](../AGENTS.md). It covers the owner's standing rules, where the work stands and what comes next.

- Whoever ends a working session updates *Where things stand* and *Next*. Keep each to a few lines and link to the ledger rather than repeating it.
- Task status lives in [LEDGER.md](LEDGER.md), and decisions in the ADRs and specs. This page only points to them.

## 1. The owner's standing rules

Frank (the owner) set these for every worker. AGENTS.md §2 makes the git and art rules binding.

| Rule | In practice |
|---|---|
| Commit locally; push only on the owner's word | `origin` is the public GitHub repo `frankev6/voxel-spacegame`. Merging to local `main` is fine; any push needs Frank's go-ahead |
| Use the Unity CLI where possible | `tools/*.sh` and the CLI over manual Editor work ([08-tools.md](08-tools.md)) |
| Keep the ledger current; record owner decisions verbatim | Quote Frank's words in the ledger log and in the *Answer* column of open questions |
| Fast validation, owner correction 2026-10-13 | Focused functional acceptance per compatible batch; broad regression at gameplay checkpoints; benchmarks/soaks opt-in. No repeated three-minute test loops or worker queues behind unrelated tests. ADR-0070 supersedes older full-suite requirements below |
| Fast fixtures, owner correction 2026-10-13 | Use weaker targets, faster firing/higher damage and short distances in tests where those values are incidental; bounded fixed ticks, no wall-clock combat waits. Preserve assertions and production balance; batch checks after implementation |
| Three reusable separate worker threads authorized 2026-10-13 | GPT-6.1-Sol high, isolated worktrees; lead reviews, fixes and integrates; no subagents. See ADR-0062 and ORCHESTRATION.md |
| Performance targets are advisory (ADR-0042, owner 2026-10-12) | Build and connect systems, then run the game. Spec numbers never block completion or later phases. At most two initial optimization passes per system/feature across all workers and handoffs; record the remaining gap and move on. See [performance policy](decisions/ADR-0042-advisory-performance-targets.md) |
| Go wide, review systems later (ADR-0019) | No per-task review gate: tasks are `done` at their Definition of Done; an in-depth system review runs per milestone, before its gate (04-workflow §8) |
| Give options, not a single proposal | Every decision for Frank comes as 2–4 options with trade-offs, recommended first |
| No Starsector art and no copyrighted images in the repository | Procedural or own-work art only |
| Fonts are SIL OFL 1.1 only | |
| AI-generated assets only with Frank's approval of each asset | Ask before generating, one asset at a time |

**How Frank decides on look and design:**
- **Show rendered visuals, not process.** Full 3D scenes, ships and game screens come before spec polish.
- **Ship lines follow Starsector's depth without copying it.** Approved 2D silhouettes come before any 3D build. Form follows function. Use asymmetry with a reason, and refit variants. Human hulls are blocky, alien hulls smooth. Factions come from the existing lore in `Import/Legacy/content/Factions` and the DESIGN-GUIDE faction section.
- **Look-book ships are concepts, not final designs**, and the 2D ship lines are not approved yet.

## 2. Where things stand (2026-12-12)

- **WLD branch only** · Summit IV (`ac380db1`) passed the build audit, 291 EditMode and 9 PlayMode tests. See `Builds/Unity/Summit4/flow.mp4` for pack ignition, Vandal and the grass, and `comparison.mp4` in the same folder for a half-speed comparison with Summit III. The Diver starts above ten rides with a single controlled seat. The camera now clears the wind bowl crest and the gravel and shadows respond to tyre and chassis height. The three lockers unlock enamel for the session. Try the western climb after a missed landing, walk up the cistern and board a moving hauler. The four longer films and six comparisons in `Builds/Unity/ValleyReview/index.html` still show Summit III. The [run record](design/wasteland/playground/README.md) separates the staged starts, fixed inputs and actual owner feedback.


- **Since 2026-11-10, all on `main` and pushed** (`origin/main` a7e3b4a4, 2026-12-01). The ledger log has the detail:
  - **FLT-017, 3D flight for every ship, on by default** (ADR-0123 amendment 1). One world switch, `Flight3DMode`. AI climbs and dives toward its target's height. Co-op stays planar. Cruise is refused while the mode is on, so by default nobody can cruise. Release builds can't turn it off (ADR-0123 open question 2, Owner).
  - **WPN-019, the charge beam:** the Convergence Lance (`wpn_charge_lance` on `weapon_charge_lance`), 20× the damage. It was merged without its audio clip, so the main beam fires silently. SPEC-21 Q71 / ledger Q503 is open.
  - **DEV-034, the district map** (ADR-0125, Daniel). M opens it, and the galaxy map moved to comma. It has 17 districts. Teleport works in the playground only. Only the Hollow, Tollhouse Nine and the Rock are built; the other 14 are plain markers with placeholder text.
  - **DEV-033:** the Quartermaster's refit bay opens the fleet-ship editor, and `give blocks=N` gives N of every block.
  - **EXT-015/016:** the board at the Table is a panel with one job, the Lantern, which becomes a planning board of six leads.
- **Performance (TST-011), local only, not merged:** `task/TST-011-integrated-game-speed` holds:
  - Astra's verified work;
  - the lead's source-only batch, none of it compiled or tested: split camera/shadow draws, VSync paced to the 60 Hz sim, sun-swept shadow culling, ray early reject, and double-buffered meshing;
  - the register checked against code, in [VERIFIED-2026-11-10](performance/VERIFIED-2026-11-10.md).
  - `tools/playtest/BENCHMARK_HOLD` blocks benchmark runs until Frank allows them. Astra's uncommitted TST-011 prep files stay uncommitted in the main checkout.
- [Original ground-game idea](design/ideas/wasteland-buggies.md) predates the branch study.

- **The extraction loop (SPEC-93, ADR-0124), built overnight 2026-11-10 on Frank's word** ("proceed with building it onto the game, write the systems first ... be autonomous and test on your own as well"). Built on `task/EXT-008-den`, merged to `main` and pushed. The den and heist design drafts are in `ArtSource/DenHeist/`, `docs/design/den-heist/` and `docs/design/places/den_*`:
  - the systems (EXT-002–006, 008): the magnet tow, the cargo rule and stowing, the station core on tethers with district blackouts, transponders, watchers, suspicion and Wanted, the alarm director, the den's socket and power;
  - the places in the playground (EXT-007–010): Tollhouse Nine at (+9 km, −7 km) and the Rock at (−6.5 km, +5.5 km), joined by a lane-gate pair; the board's six jobs; dig, build and the den attack. `extraction status`, `goto=den|lantern|table|cradle|<poi>`, `tools/build-extraction.sh` rebuilds the content;
  - verified live: dig, plate, gun, cut, alarm, tow, stow, gate, socket, Installed; `ExtractionLoopTests` (PlayMode) passes. Open defaults are SPEC-93 §10 questions 6–11.
  - **Playtesting the loop by hand** (open this worktree or local `main` in the Editor, Play, enter the playground; you fly the Wraith). `extraction hold t=200` once (the Wraith has no cargo blocks; it lasts the session), then `extraction goto=den` to start at the Rock. The Table is in the cave, under a pulsing cyan orb, and the HUD marks THE TABLE (F) and the SOCKET within 3 km; F there opens the board: Enter takes the one job, the Lantern; the board then becomes its planning board of six leads (Up/Down read them, Enter tracks one: its stops go on the HUD), F closes (`extraction goto=table` puts you there). Lantern Night starts three minutes after you arrive. Keys while flying: U magnet, O transponder, F2 cut, F3 stow/unstow, F4 dig, F6 build, F7 next build. Fly through the den's gate to Tollhouse Nine, down the Well to the Cradle, cut the six tethers, magnet the core, drag it out along the core road, stow it, escape through the lane gate home, unstow at the socket. Shortcuts: `extraction goto=lantern|cradle|den|table`, `extraction status`, `extraction heist dimming`. `playground ship=ship_vesper_hauler` flies the 200 t hauler (no hold command).
  - Frank's mid-night correction ("avoid all the issues ... ships colliding, spawning inside eachother, running into the station, den and station just exploding random blocks out of nowhere ... add new textures ... make it have its own voice ... make the inside of the station feel truly spectacle"): EXT-013 (RamImmune scenery and scrapes, spawn clearance, traffic in open air with `extraction routes` 0/23 blocked, the false depot fire on arrival) and EXT-014 (ten surfaces of the Lantern's own in brick slices 16–25, `block_lantern_*`; `LanternAtmosphere`: the Well of rising paper lanterns, searchlight beams that sweep with their watchers, the core's beating halo and its column up the Well when the Grate lifts, the blackout as a line of lanterns going out, alarm strobes, the town's grade). Screenshots in `Logs/playtest/atmo*.png`.

- **Latest: owner-directed performance round completed locally.** Lead + two Astra light workers audited runtime/loading/authoring/tooling. Largest Hollow blueprint reconstruction is **3.16x faster** (19.75 → 6.24 ms median), catalog refresh 2.04x, integrity selection 5.81–10.90x, box removal 1.81x. Quality and physics settings unchanged. Combined 52 tests and final overlapping 32 codec tests pass; compile clean. [Audit, evidence and limitations](performance/2026-11-audit.md). No claim of doubled whole-game FPS; no push.

- **Last game work: 2026-11-04/05, by Daniel, the second developer** (pushed to `origin/main`):
  - the control sheet (DEV-029) and its Flight configs panel (DEV-030);
  - experimental 3D flight (FLT-016, ADR-0123; DEV-031 `flight3d`) and the `freeaim` camera (CAM-013);
  - playground entry from any scene (DEV-032);
  - grouped settings controls (HUD-021).
- **Before that:** exploration slice phase 1 on 2026-10-21 (TRV-015 in-world cruise, ADR-0122; DEV-028 the Hollow system).
- Fetch and merge `origin/main` before starting: Daniel pushes there. The newest LEDGER log entries have the detail.
- **Since QA-001 (2026-10-14), all merged:**
  - QA-001 itself;
  - co-op (NET-001…019, ADR-0117);
  - racing and hazards (SPEC-91, SPEC-92, ADR-0118–0121);
  - the playground hub, then the Hollow as the playground;
  - the Xeno swarm scenario;
  - DMG-020 and ABL-006;
  - the feel prototype (auto-aim, camera presets, VESHA);
  - the HUD redesign;
  - phase 1.
  [HANDOFF-ASTRA.md](HANDOFF-ASTRA.md) summarises each.
- **Known issues:**
  - loading a save can fail with "No participant restore is active" (`GameSession.RestoreFrom`, `GameSession.cs:259`);
  - `tools/check-docs.py` reports DMG-020 undefined in any spec;
  - EditMode tests already failing on `main`: `ConventionsTests`, `GamepadTests.AllFlightActionsBound`, `SettingsViewTests.Slider_PersistsImmediately`, `ThemeFilesTests` (toast.uss). [HANDOFF-ASTRA.md](HANDOFF-ASTRA.md) §5 has the details;
  - the heat zone does nothing until phase 6.
- **Paused:** the three GPT-6.1-Sol workers in [ORCHESTRATION.md](ORCHESTRATION.md) (paused since 2026-10-14). That page is out of date.
- **Uncommitted on purpose:** the URP global settings asset that Unity rewrites on open.

## 3. Next

**On the WLD branch** · WLD-010 and WLD-012 remain open for the [visual comparison and human playtest](specs/SPEC-94-wasteland.md#11-references-and-final-playtest). Record what a fresh player discovers without help and how steering, exits, the pack and camera feel. Tap the jets, boost Vandal on the steps and approach the grass from both banks. Watch the gravel behind Breakwater, the dusk sand, the water’s edge and the gorge hairpin. The two valley passes and four scripted films are in the build record. Keep the single driver, shared voxel and network contracts, and local WLD branch. Flag Unity blockers immediately.

Performance follow-ups are ranked in the [audit](performance/2026-11-audit.md). Further runtime tuning needs a focused integrated capture (render/presentation waits and sampler overhead); codec has used two initial passes. Continue the gameplay priorities below unless Frank directs more optimization.

1. Performance: once Frank allows runs, compile the TST-011 branch, run its focused EditMode tests and check it by eye in the Hollow, then merge it. Ranked follow-ups are in [VERIFIED-2026-11-10](performance/VERIFIED-2026-11-10.md) §4.
2. Extraction: fly each job's route out of Tollhouse Nine (EXT-007 acceptance asks for four of six), then co-op replication (EXT-012); Frank answers SPEC-93 §10 questions 6–11.
3. (Superseded by the extraction pivot, 2026-11-10) Exploration slice phase 2: "?" contacts and the loud ping. Phases 3–7 follow in order ([exploration-slice.md](design/exploration/exploration-slice.md)), each proven by a playground scenario before the next.
4. Fix the save-load error above.
5. Still waiting on Frank (also SPEC-21 Q71, ADR-0123 Q2):
   - art approval of the magnet block, the UI sounds and the baked plating and debris textures (`docs/design/asset-manifest.csv` status `review`);
   - whether small debris chunks drop scrap.
6. Not done yet:
   - navigation strobes (per-grid hull anchors);
   - GRAVID, LAMPREY and CRINOID;
   - per-faction team colours in the pooled path.

An independent reviewer still starts at [scope and access only](QA-REVIEWER-PROMPT.md).
