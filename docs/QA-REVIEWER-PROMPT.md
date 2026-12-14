# Independent Drywake review

Review the revision and native build in the handoff. Confirm that they match. Read [the scope](specs/SPEC-94-wasteland.md), [the design targets](design/DESIGN-GUIDE.md) and [the testing policy](05-testing.md). Check the owner’s request against observed behavior before reading the implementation report.

For a new or revised model, use the [Forge and merchant examples](design/DESIGN-GUIDE.md#modeling-monsters-and-other-subjects) to judge the finish. Name which action you can read at player scale. Check the side or reverse view and any reachable interior. If the silhouette, support or motion fails there, report the failing angle and pose. Keep private encounters out of public evidence.

For post-MVP candidates also use [the proposed integration brief](POST-MVP.md) and [Expedition route](QA-EXPEDITION.md) for the implemented scope. Keep planned features distinct from release claims.

1. Start the unmodified app and follow [the player routes](QA-PLAYGROUND.md). Where possible observe a fresh player first. Separate human experience, your observations, automated assertions and staged footage.
2. Try a failure case. Repeat through another camera, vehicle or material. Verify that repair, camera changes, pause and reset preserve the intended state.
3. Trace a surprising result through input, the committed fixed tick, presentation and packed assets. Check the source revision, exit codes, fresh XML, actual case names, logs and the exact capture sequence. Inspect adjacent frames at the moment of failure.
4. Report issues in impact order. Include the smallest reproduction, expected behavior, actual behavior, evidence link and likely owner. If no issue reproduces, say which checks ran and which remain untested. Keep outstanding human or visual decisions open.

Coordinate Editor use with the lead. Never edit C# during an Editor run. No public actions are implied by a review.
