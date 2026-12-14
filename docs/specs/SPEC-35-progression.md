# SPEC-35 — A reason to take the long route home

| | |
|---|---|
| **Status** | Proposed implementation after the accepted solo MVP. Values are initial fixtures. |
| **Area code** | PROG |
| **Module(s)** | Game.App, Game.Data, Game.Persistence, Game.Input |
| **Depends on specs** | SPEC-94, SPEC-06, SPEC-15, SPEC-34, SPEC-95, SPEC-97, SPEC-98, SPEC-99 |
| **Milestone** | M4 · see [playable sequence](../ROADMAP.md) for release order |

[Start here](../POST-MVP.md) · [Current writers](../01-architecture.md#8-state-ownership-single-writer) · [Acceptance](../05-testing.md)

## 1. Purpose

A good first evening ends with a vehicle that only exists because of where you went. Discover why a cable route failed, rebuild part of it, take a hard climb with a component you recognised in the sand and come home with a plan for tomorrow. Knowledge, physical access and the state of the workshop are the progression.

## 2. Scope

Propose a persistent Expedition alongside the accepted Playground. No levelling the Diver, mandatory daily work, blind rarity rolls or timed loss while offline. Define starting stock, technology access, purchasing, crafting prices, mechanical consequences, alternative supply, difficulty and a first complete chapter. Use the same authored terrain, handling, kit and seat rules. Reset disposable test sessions by confirmed action. Never import a Playground item into a paid world. Local plan drawings have no purchasing power.

## 3. Decisions

### Two ways to enter the same valley

| Rule | Playground | Expedition |
|---|---|---|
| Entry | Current fast spawn. Free edits and eleven usable machines across ten Switchyard pitches and the lake. | New or Continue. One running carrier in the work bay and a walkable way to the first salvage. Other pitches show tyre outlines and example drawings. |
| Transport | Restore the intended build free for the session. | Parts have a physical source. Restore via local quote. An emergency hand tool and trolley always exist. |
| World | Existing sights, opt-in practice, free experimentation and reset. | Shared discoveries, real wear, limited stock, active travellers, earned modifications and world saves. |
| Access | Keep all approved rides and controls. | A player may draw anything. Assembly requires actual parts. A learned recipe is a reproducible method. A found device already works without a recipe. |

Do not put a yard of intact loan vehicles in Expedition and then try to prevent dismantling them with arbitrary locks. One active vehicle per Diver. Leave any number of built machines in physical places within authored limits, subject to persistence and storage. No fleet screen, stored command group or remotely summoned cargo. A new crew member arrives on foot with personal kit. The shared stockpile and chapter do not reset.

### The initial state is a test fixture

At generation one, give the world the **8×16 carrier** in RIG §5, empty rack, hand bench, powered press, unpowered lift, permanent 12 kW emergency feed, receipt stand, four starter shelves and a route table. Start with 0 chits, two patch kits, four 2×1×2 Trestle pieces, one standard wheel, a winch and a lug in storage. Supply one manual jack and trolley as non-tradable services. No lift pads, free rare cores or hidden premium parts. Give each actor stock suit, cutter, jetpack and access to the same building tools. No second saleable starter on rejoin.

Set initial ordinary definitions from the current catalogue. The spare wheel must match the standard carrier hub. Rotate the loose 2×6×6 spare flat into a 6×2×6 shelf volume. Validate storage orientation independently of its installed hub orientation. Seed Foundry, Trestle, brackets, rack, patch and tow recipes. Show the eleven drawings at the table with their full parts list. The other machines remain instantly playable in Playground. Learning that Undertow uses four pads can happen before finding one.

## 4. Data model

| World record | Authoritative contents |
|---|---|
| Knowledge | Stable fact and recipe keys, actual evidence, first observation tick, discovering actor, known relation edges. A fact never grants a duplicate physical item. |
| Price sheet | Sheet revision, post, type, condition minimum, input and output, stock location, price, payout and next eligible supply event. |
| Wallet | World-owned integer chits, monotonically increasing revision and receipt keys. Clamp valid balances to 0…999,999. Never truncate a transaction to fit. |
| Craft job | HOME work record and HAUL escrow. Recipe version, cost, duration and required machine are fixed at start. |
| Chapter | World milestone facts, chosen disposition of the final delivery, optional unresolved side leads, completed payoff keys. A milestone is an observation of committed state. |
| Player settings | Local discovery visibility, assist strength, cue preferences and accessibility. Never feed preferences into authoritative prices, chase knowledge or ownership. |

Material stock is physical. A sealed 1 kg metal packet is a 1×1×1 item. A labelled bin takes up one shelf socket, up to 60 packets with a 4 kg tare, and exposes actual child IDs. Give bins a dedicated bulk socket class for packets only. Treat as a storage fixture, never a nested case. Transfers and counts obey the 80 kg shelf limit. Prevent large salvage turning into thousands of loose shapes by binding packet IDs to a single recoverable bundle.

## 5. Systems, services and flow

The [living ocean](SPEC-36-living-ocean.md) contributes the south apron stock, two common press patterns and a unique recoverable vane. Include §6–7 of that specification in balance and recovery checks. The chapter must support diving at release. A player can reach either ending without diving.

### 5.1 A progression that survives sequence breaks

| Observation | World consequence | Alternative if missed |
|---|---|---|
| Find a stamped rail at the ferry or inspect an empty carrier rack | Trace the compatible mounting plate and winch eye. Open the rack lesson and a bearing to Dead Weight. | Release the pad first. Learn the rail by fitting it. |
| Recover a relay at the cable crawler | Add a parts list for a charging station and mark the dormant line at home. | Trade for the same relay from the Stitchers. |
| Operate one lift pad on a rise or the home lift | Reveal the next two independent sources and the old pressure test on the brine wall. | Inspect any working pad at the Sounders’ scale. |
| Reach the Hanging Flume wet, dry or by stair | Record the actual silhouette and catch drain separately. The mural suggests where the last evacuees went. | Working from below or entering backwards reveals the same material evidence. |
| Complete a road job, lawful job or service exchange | Give a real part or physically check in the retained prize. Apply one crew outcome. | Rebuild a ruined core or work to buy the missing component. |
| Reconnect the intake regulator at home or return it to the water circuit | Change a persistent light, pump and sound at that physical location. Add the counterparty’s account of the last ferry. | Locate the second-hand regulator or borrow another by moving the original. Never leave a compulsory narrative flag on a destroyed note. |

A temporary pin may guide a route. It cannot set a discovery by distance alone. A destroyed clue leaves another observable clue, a damaged journal rubbing if previously read, or a neutral field copy. Never mark the original still intact. Treat a player joining late as a reader of shared knowledge, never as the recipient of another world reward.

### 5.2 The physical economy

All numbers below are the first measurable balance fixture. Use the definition’s authored mass and health. Every build has a mass floor for material input. Never extract more metal by crafting and breaking a part. Quantities are whole units. Salvage into sealed packets only when dismantled at the press. A field wreck yields a single recoverable scrap bundle on breakage. Its receipt prevents a second dismantle yield.

| Output | Cost and machine | Initial duration | Effect |
|---|---|---|---|
| Patch kit, 1 kg | Two metal packets, hand bench | 120 granted ticks | Consume one to restore up to 24 HP on a single present fitting. Show any wasted amount. |
| Common cast or frame assembly | ceil(dry grams / 1,000) packets, hand bench through 12 kg else press | 120 manual or 360 powered ticks | Emit one new fitting. Keep the original plan and orientation separate. |
| Winch and lug | Nine packets and a recovered relay pattern, press | 480 powered ticks | Two outputs reserved together. The original starter pair is available without this recipe. |
| Standard wheel, 59 kg | Sixty packets and a hub pattern, press | 720 powered ticks | New wheel and integral spring. The drawing is available for inspection on day one. |
| Rebuild a pad | One 36 kg ruined core and eight packets, press | 900 powered ticks | Retire the core. New pad, 44 kg, 48/71 HP, inherits scar lineage. A patch can restore the remainder. |
| Rebuild a burned regulator | One 12 kg shell, four packets, press | 600 powered ticks | One 16 kg unit. Cannot also cash out the shell as scrap. |
| Emergency cable repair | No found item, any crew’s foot work | Three actual marks and return to the counter | One service receipt. Choose four chits or four packets. Never grant both. |

For other proposed designs, print a data sheet with compatible definition version, required pattern, station, output count, exact gram floor and by-products. A blank sheet disables craft and shows where to obtain the original. Recognise a pattern by completing an inspect action on an accessible installed item at the bench. Scanning preserves the item’s wear. Scanning a rare unit teaches restoration only. Crafting the scarce part still needs a matching core.

Deconstruction returns floor(0.6 × dry kg × current HP / max HP) metal packets for an ordinary item. A 59 kg undamaged wheel yields 35, a broken one yields no full packets. At zero HP keep a field bundle as visual evidence or explicitly spend the ID without an output. Rare parts yield a single ruined core or shell **instead**. Never dismantle borrowed service tools. Keep all batch outputs in a reserved receiving bin. If a source weighs less than a kilogram, show the zero yield before taking it.

### 5.3 Buying, selling and a fair fallback

At a service counter show a real output plus **Needs**, **Gives**, condition, mass, stock left, transfer method and return route. Prices in chits are fixed in the first build. Metal packet buy 2, sell 1. Patch kit buy 5, sell 2. Standard wheel buy 40, sell 7. Relay buy 12, sell 4. Ceramic seal buy 10, sell 3. Pad buy 32, sell 12. Regulator buy 24, sell 9. The counter asks the greatest of ceil(list buy × HP / max HP), full-condition dismantling yield in packets at one chit each, and full list sell + 1. Pay floor(list sell × HP / max HP). Use positive integer ceiling division. The material floor applies only to ordinary recyclable devices. Keep pad and regulator scrap yield zero. A used standard wheel at 1 HP still costs 35 because it can be repaired and stripped. Otherwise buying a damaged wheel, patching it and selling the metal prints money. Sealed packets, patch kits, relay and seal are indivisible supplies. Trade these at list with no patching or dismantling. Do not sell an item with no published price. Include all descendants when checking disputed custody. No trading zero-HP goods except marked core contracts. Sell a single used unit back to the same stall and keep its ID and health. A zero-interest buy/sell round trip must never be profitable. Check all item and dismantling exchanges for loops before content release.

A quote lasts 900 ticks and reserves nothing. Recompute both trays and wallet revision on commit. A buyer must arrange room. Take funds and deliver the named item in one receipt. A full tray, moved queue, changed standing, missing stock, invalid deposit or insufficient balance leaves both sides untouched. Co-op: both actors see the current shared balance. A purchase at 20 chits or more needs a second connected actor’s assent within 600 ticks when both are present. Disconnect cancels the pending request. A solo player can request again. Never consume a guest’s held goods by proximity.

Each crew starts with two ordinary service offers and an actual named scarce delivery when eligible. A returned supply run brings one recorded lot only after a new route cycle, no sooner than 10,800 active ticks since its previous delivery. A blocked road pauses those deliveries. A foot service receipt can always buy stock at the neutral stand. Keep relay, ceramic seal, common wheel and pad on the neutral reserve list. Every second completed service opens a paid reserve lot of one missing essential at its normal price, even if the road is cut. Use an inbound supply receipt and a portable stall. That prevents the last functional technology being locked behind its own repair. Different crews can offer the same function. Show the source and delay. No loot reload, time-of-day shortcut or reconnect refill.

### 5.4 Early chapter, called The Last Share

**Repeatable loop.** Pick a landmark and a question. Fit the one active machine for the approach and leave room for the return. Explore on foot, by pack or by vehicle. Learn how the place works, then earn, recover or take a specific piece. Get it home in its actual condition. Decide who gets its use. Put the change under load where the old machine struggled and show a new destination from there. A discovery or working shortcut can make an empty-handed trip worthwhile. Preserve peaceful leads alongside the heists and keep the box of free parts in Playground.

**First outing.** Inspect the vacant lift, find the mark under the ferry and secure the first pad. Return on the same carrier. Let the player keep it on the hoist to expose a damaged underside or fit it to the carrier for a loaded return up the shelf. A single pad assists an axle. Only the hardware check needs to try both arrangements. Show what changed on the same hill or in the same trench. The second outing should start because the driver saw something above that hill. A player who leaves on foot can take the stair to the Hanging Flume immediately.

**Middle.** Two receipts use the same punch as the thirtieth gauge. One is stamped at a moving scale, one behind the lower water regulator. Inspect either before accepting a lead. The Sounders will let a player earn a pad by servicing a blocked turnaround, delivering an ordinary relay and completing one loading shift. The Lockkeepers exchange a regulator for restoring two real broken conduit sections and carrying a seal to the service landing. If a turnout is clear, substitute inspection of three painted load markers. If a conduit was repaired or destroyed, inspect its two test taps or the portable service stand. If a landing is gone use the crew’s alternate stop. Both jobs consume the named goods at the actual counter. The faction grants one registered item on completion. The convoy and pump heists are alternate paths. Each legal supply is separate from the job prize. Never offer both for a single underlying ID.

**A first ending.** Trace the shared gauge and the two accounts back to the travelling street. The player learns that the last berth was a freight allowance set aside for anyone left below. Restore a public regulator and watch the water climb the last working stair. Alternatively, install it at the Switchyard, charge a buffer and use the hoist to lift a stranded empty skiff with the same stamped number. The regulator feeds the press buffer only. Run the skiff hoist from the separate 12 kW apron service and an actual pad. If none is available, keep the public ending reachable on foot and advertise the neutral pad reserve. A visible plate and an audible answer remain at the site where the unit currently works. The journal remembers what happened first. Pay the chapter receipt once. Allow moving the regulator later, updating physical effects without replaying the reward or undoing knowledge. A destroyed mechanism can be reconstructed at its surviving template. No credits lock or loss of free exploration.

**Regulator rule.** In the home socket store 120 kJ maximum (7,200,000 watt-ticks) from otherwise idle supply at up to 4 kW, deliver up to 12 kW only to an interrupted press. Ten full seconds at 12 kW consumes the entire reserve. Input and output cannot occur in the same tick. Detachment preserves remaining energy and never grants the handling of a vehicle pad. A public installation powers its local water circuit only.

### 5.5 Measure pacing and freedom

**Early experiment proposed in WLD-029.** Before building the full chapter, test one ferry, one scarred pad, one physical stand and two working sockets in an expendable session. Keep an ordinary route up the hill. A broken cable seen from its crest points toward the scale. A matching clamp glimpsed on passing freight suggests another source. Let the player choose. Withhold the job list and ask for no particular destination. Record what they chose next, what they changed for that trip, where the pad stayed, whether they could explain the trade and how often an empty return felt wasted. Try a fresh set of drivers with the two clues reversed. If neither clue earns a second trip, revise placement and payoff before adding more tasks or raising rewards. This is a design test. The dependency graph and release checks stay in force.

Log in a consented local QA session the first deliberate change, first unsupported build, first missed affordance, first useful payload, forced empty trips and second self-chosen destination. Pilot goals are a usable change in five minutes and a useful homecoming within 15–25 minutes for someone who follows the lead. These are diagnostic. Do not put a clock on discovery. Record how a service-only, exploration-first and pursuit-first playthrough each reach working hardware. If foot work dominates, change reward and travel lengths before adding tiers.

## 6. Public API and integration boundaries

World progress reads committed HAUL transfers, actual CIV services and WILD discoveries. A proposed progression owner alone authorises chits, unlocks and one-time keys. Station code owns productive ticks. World save DLOG stores outcomes and quotes are transient. DLIF stores standings. DITM stores held charge. Use the shared action order and contract review before adding writers. Keep the table and journal as read-only projections with requests.

## 7. Edge cases and failure behaviour

Never count a completed role twice when two players are present. Refusing a purchase returns the item to its tray. Losing the last home tool exposes a passive fallback. At −3 with all roads closed, a free service can restore access. A user who sees the hidden room first need never reproduce a prescribed route. A reset cannot carry chits into the next world. Disconnect during a confirmation, interruption after delivery and loading an older whole generation have distinct receipts. Altering a physical choice updates ongoing effects even if the first ending stays in the log.

## 8. Performance and resource lifetime

Bound outstanding quotes to one per actor. Index facts and terminal payment keys by stable identity. No whole-world scans for an inventory panel. Run a simulated season with 10,000 offers, recurring deliveries and interrupted manufacturing. Measure retained receipts and control history, compact only with durable allocation and replay protection. No optimisation work before an integrated profile.

## 9. Tasks

### PROG-001 — Separate world rules and the starter kit
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** WLD-023, RIG-004, HAUL-001
- **Do:** Create an isolated fixture, seed the exact carrier and shelf manifest once per world. Use temporary item adapters until HAUL integration.
- **Files:** DrywakePlayer, Valley, stock manifests and mode chooser
- **Acceptance criteria:** Playground still has ten Switchyard machines plus Lantern at the slipway. Expedition has one active starter, no pad and a physical route to a first job.
- **Tests:** ExpeditionStartTests new, reset, guest retries and imported blueprint shortages.

### PROG-002 — Implement recipes and restoration yields
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** PROG-001, HOME-004
- **Do:** Specify output locations and conservation per recipe. Validate every legal yield and machine.
- **Files:** Recipe definitions, powered and hand stations
- **Acceptance criteria:** Recover and patch the 48 HP unit. No inputs remain in escrow on completion.
- **Tests:** RecipeTests mass bounds, worn wheel, two outputs, interruption and full bin.

### PROG-003 — Trade at a real post
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** PROG-002, CIV-006, KEEP-004
- **Do:** Implement fixtures, prices, actual deliveries and neutral reserves. Carry stock across a reload.
- **Files:** CIV counters, wallet, transaction log
- **Acceptance criteria:** Purchase one pad, leave the road blocked, earn and redeem a recovery offer without reset.
- **Tests:** TradeTests boundary funds, stale quote, duplicate receipt, exhaustively search profitable conversion cycles.

### PROG-004 — Pay for knowledge and service once
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** PROG-003, WILD-006, HAUL-007, RAID-007, KEEP-006
- **Do:** Implement alternate evidence, two lawful procedures and paid restoration.
- **Files:** Field notes, post work, route table
- **Acceptance criteria:** Complete each without initiating a chase. The visible reward is one named item at the counter.
- **Tests:** ServiceRouteTests alternate order, source missing, ceiling standing and rejoin.

### PROG-005 — Make the chapter change the world
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** PROG-004, RAID-007, WILD-007, HOME-005
- **Do:** Author both evidence paths, stamped skiff, final machinery and reversible effects.
- **Files:** Expedition facts, physical sockets, skiff animation and audio
- **Acceptance criteria:** Restart and move the regulator between sockets. The log retains one first answer and only the powered location responds.
- **Tests:** LastShareTests service and raid sources, simultaneous actuation, lost chamber, 600 tick energy depletion.

### PROG-006 — Protect shared ownership and balance the routes
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** PROG-005, RAID-008, KEEP-007, DUO-010, CIV-008
- **Do:** Implement high-value assent, cancel stale offers, test peer settlement and stress the economy.
- **Files:** Shared progression bridge, balance fixtures and onboarding
- **Acceptance criteria:** Concurrent purchases never overdraft. A fresh participant can learn the history without cloning rewards.
- **Tests:** CrewEconomyTests disconnection, service-only recovery from −3, closure and all route variants.

### PROG-007 — Review the first complete playable chapter
- **Milestone:** M4
- **Tier:** frontier
- **Depends on:** PROG-006, WILD-010, RIG-010, DVR-006, HOME-006, UXD-009, TIDE-010
- **Do:** Rebuild the exact final revision and repeat UXD-008 and UXD-009 with the release scenarios in [QA-EXPEDITION](../QA-EXPEDITION.md). Perform independent technical review and an unbriefed player session.
- **Files:** QA-PLAYGROUND, review guide, release record and native players
- **Acceptance criteria:** A new chapter can be played solo or with a friend through discovery, engineering, loss, homecoming and return. The free playground remains intact.
- **Tests:** Full edit/play suites and release audit, cross-platform user evidence, independent review, unresolved observations and source hashes.

## 10. Open questions and working defaults

Assume shared wallet, short service jobs, authored scarcity and reversible endings. Balance needs observation. The two-player spending threshold, chits and chapter story are proposals. Revisit the price sheet after measuring real effort and profitable conversions.

## 11. References and native proof

[House](SPEC-15-switchyard.md) · [Crew](SPEC-34-factions.md) · [Crossings](SPEC-98-living-valley.md) · [Heists](SPEC-99-road-heists.md)

Start a genuine empty world on each supported OS. Compare an early failure, a peaceful recovery and a successful risky job. Give one player no directions. Collect exact receipts, an edited time budget with cuts labelled and an uncut homecoming through the same doorway. Reopen after the ending and change the physical choice.
