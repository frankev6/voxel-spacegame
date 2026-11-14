using System;
using System.Collections.Generic;
using Game.Core;
using Game.Core.Net;
using Unity.Collections;
using Unity.Entities;

namespace Game.App.Session
{
    /// <summary>Which machines run a system in a co-op session (ADR-0116 §4).</summary>
    public enum SystemAuthority : byte
    {
        Both = 0,           // runs everywhere, unchanged (presentation-facing, derived stats, cosmetic weapons on guests)
        AuthorityOnly = 1,  // solo and host only: AI, damage, splits, encounters, origin rebasing
        GuestOnly = 2,      // co-op guests only (replica apply, body sync, damage drain)
        HostOnly = 3,       // co-op host only (capture, remote pilots)
        Session = 4,        // host and guest while a session is live, never in solo (transport send)
    }

    /// <summary>ADR-0116 §4: the one place that decides which systems run for a role. Every system in the fixed step, GameInitGroup and
    /// WorldGroup is listed by name; RoleSystemPolicyTests fails for an unlisted one. Main thread.</summary>
    public static class RoleSystemPolicy
    {
        [StaticStateOk("immutable table built once")]
        public static readonly IReadOnlyDictionary<string, SystemAuthority> Table = new Dictionary<string, SystemAuthority>
        {
            // GameInitGroup
            ["OriginRebaseSystem"] = SystemAuthority.AuthorityOnly,
            ["PlayerInputSampleSystem"] = SystemAuthority.Both,
            ["PlayerCommandReplaySystem"] = SystemAuthority.Both,
            ["PlayerCommandRecordSystem"] = SystemAuthority.Both,
            ["PilotSetupSystem"] = SystemAuthority.Both,
            ["GridSpawnSystem"] = SystemAuthority.Both,
            ["GridSpawnBodyInitSystem"] = SystemAuthority.Both,
            ["PowerInitSystem"] = SystemAuthority.Both,
            ["PowerRegistrationSystem"] = SystemAuthority.Both,
            ["ThrusterInitSystem"] = SystemAuthority.Both,
            ["WeaponInitSystem"] = SystemAuthority.Both,
            ["SalvagePullSystem"] = SystemAuthority.Both,                // ADR-0117 applier: the pull animation
            ["SalvageDespawnSystem"] = SystemAuthority.AuthorityOnly,    // ADR-0117 decider: despawn after the last wave
            ["SceneNavigationBridgeSystem"] = SystemAuthority.Both,
            ["ReplicaApplySystem"] = SystemAuthority.GuestOnly,
            // GameplayPrePhysicsGroup and its subgroups
            ["FactionStandingSystem"] = SystemAuthority.AuthorityOnly,
            ["PilotInteractCountSystem"] = SystemAuthority.Both,          // ADR-0117: each pilot's Interact presses
            ["PlayerCommandApplySystem"] = SystemAuthority.Both,          // guests: their own ship's cosmetic weapons fire at once
            ["RemotePilotReceiveSystem"] = SystemAuthority.HostOnly,
            ["RemotePilotApplySystem"] = SystemAuthority.HostOnly,
            ["AiAnchorShiftSystem"] = SystemAuthority.AuthorityOnly,
            ["AiDecisionSystem"] = SystemAuthority.AuthorityOnly,
            ["TargetOverrideSystem"] = SystemAuthority.AuthorityOnly,    // HAZ-020: TargetPolicy actions and the race leader for turrets
            ["AiSteeringSystem"] = SystemAuthority.AuthorityOnly,
            ["RacerPilotSystem"] = SystemAuthority.AuthorityOnly,        // RACE-017: AI racers; their ships replicate
            ["FleetSystem"] = SystemAuthority.AuthorityOnly,
            ["PlayerCombatStatusSystem"] = SystemAuthority.AuthorityOnly,     // ADR-0117 decider: every pilot's combat status
            ["PlayerCombatStatusSyncSystem"] = SystemAuthority.Both,          // ADR-0117 derivation: this machine's pilot into the singleton
            ["PlayerTargetingSystem"] = SystemAuthority.Both,             // guests: their own target lock for the HUD
            ["BodyOnRailsSystem"] = SystemAuthority.Both,
            ["ShieldPowerDemandSystem"] = SystemAuthority.Both,
            ["ThrusterPowerDemandSystem"] = SystemAuthority.Both,
            ["WeaponPowerDemandSystem"] = SystemAuthority.Both,
            ["StatusSystem"] = SystemAuthority.Both,
            ["PowerAllocationSystem"] = SystemAuthority.Both,
            ["ShipStatsAggregateSystem"] = SystemAuthority.Both,
            ["PropulsionStatsSystem"] = SystemAuthority.Both,
            ["WeaponStatsSystem"] = SystemAuthority.Both,
            ["PropulsionSystem"] = SystemAuthority.Both,                  // guests: flies their own predicted ship; kinematic replicas have no inverse mass
            ["CruiseSystem"] = SystemAuthority.Both,                      // ADR-0122: guests cruise their own predicted ship
            ["CruiseDriveSystem"] = SystemAuthority.Both,                 // same: dynamic bodies only
            ["PlanarConstraintSystem"] = SystemAuthority.Both,            // same: dynamic bodies only
            ["Flight3DModeSystem"] = SystemAuthority.Both,                // ADR-0123: counts the switch off outside Solo, so a guest's own ship levels and stays planar
            ["WeaponAimSystem"] = SystemAuthority.Both,
            ["WeaponFireSystem"] = SystemAuthority.Both,
            ["ProjectileShotHandlerSystem"] = SystemAuthority.Both,
            ["BeamShotHandlerSystem"] = SystemAuthority.Both,
            ["ChargeBeamShotHandlerSystem"] = SystemAuthority.Both,      // WPN-019: as the beam handler
            ["AbilityTimerSystem"] = SystemAuthority.Both,               // ADR-0117 derivation: cooldowns, charges, boost expiry
            ["AbilitySlotApplySystem"] = SystemAuthority.Both,           // ADR-0117 applier: guests feed it the host's slot decisions
            ["AbilitySystem"] = SystemAuthority.AuthorityOnly,           // ADR-0117 decider: slot resync, power grants, presses
            ["EmergencyRepairSystem"] = SystemAuthority.AuthorityOnly,   // ABL-006 decider: what a repair rebuilds and what it costs
            ["ShieldToggleEffectSystem"] = SystemAuthority.Both,         // ADR-0117 applier
            ["StatBoostEffectSystem"] = SystemAuthority.Both,            // ADR-0117 applier: a guest's own prediction includes its boosts
            ["AbilityFeedbackSystem"] = SystemAuthority.Both,            // ADR-0117 applier: activation cue and effect
            ["ColliderSwapSystem"] = SystemAuthority.Both,
            ["GridBodyInitSystem"] = SystemAuthority.Both,
            ["ReplicaBodySyncSystem"] = SystemAuthority.GuestOnly,
            // PhysicsSimulationGroup
            ["SplitGraceContactSystem"] = SystemAuthority.AuthorityOnly,
            // GameplayPostPhysicsGroup
            ["SpatialHashBuildSystem"] = SystemAuthority.Both,
            ["DamageStreamsSystem"] = SystemAuthority.Both,
            ["RecoilSystem"] = SystemAuthority.Both,                     // SPEC-91: shooters feel their own recoil at once
            ["ZoneSystem"] = SystemAuthority.Both,
            ["WallEmitterSystem"] = SystemAuthority.Both,                // RACE-016: spatial, so every machine drops the same spans
            ["SpinLimitSystem"] = SystemAuthority.Both,                  // RACE-016: every machine flies its own ships
            ["MineSystem"] = SystemAuthority.AuthorityOnly,              // SPEC-91: arm, trigger and detonate; mines replicate as grids
            ["PickupSystem"] = SystemAuthority.AuthorityOnly,
            ["PulseSystem"] = SystemAuthority.AuthorityOnly,             // HAZ-016: pulse damage and shield drain; one raycast per ship per pulse            // HAZ-019: who collects a canister; the grant and its despawn
            ["MineAnchorSystem"] = SystemAuthority.Both,                 // SPEC-91: the anchor spring on every machine
            ["RaceSystem"] = SystemAuthority.AuthorityOnly,              // SPEC-92: phases, laps, places and respawns; RaceState to guests
            ["CoreTetherSystem"] = SystemAuthority.AuthorityOnly,        // EXT-004: which tethers are cut, blackouts, the core freed
            ["CoreHoldSystem"] = SystemAuthority.Both,                   // EXT-004: every machine holds a tethered core at its pose
            ["WatchSystem"] = SystemAuthority.AuthorityOnly,             // EXT-005: suspicion and who is wanted
            ["HeistDirector"] = SystemAuthority.AuthorityOnly,           // EXT-006: the alarm timeline and outcomes
            ["CoreSocketSystem"] = SystemAuthority.AuthorityOnly,        // EXT-008: a core installs in the den's socket
            ["DenPowerSystem"] = SystemAuthority.AuthorityOnly,          // EXT-008: unpowered den guns hold fire
            ["TowSystem"] = SystemAuthority.Both,                        // EXT-002: cable pulls on every machine (same poses, same pulls)
            ["EngineWashSystem"] = SystemAuthority.Both,                 // HAZ-017: wash pushes on every machine; heat damage on the authority
            ["MoverSystem"] = SystemAuthority.AuthorityOnly,
            ["PortalDecideSystem"] = SystemAuthority.AuthorityOnly,      // HAZ-021: who transits a portal, and its jam
            ["PortalTransitSystem"] = SystemAuthority.Both,              // HAZ-021: every machine moves the transiting root
            ["MechanismSystem"] = SystemAuthority.AuthorityOnly,         // HAZ-014 decider: triggers to action records (ADR-0119)             // HAZ-013 decider: moving structures (ADR-0119)
            ["ImpulseApplySystem"] = SystemAuthority.Both,               // ADR-0117 applier: damage and requested impulses
            ["ExternalPushFeedbackSystem"] = SystemAuthority.Both,       // HAZ-005: camera-shake events from this machine's applied pushes
            ["ImpactEventSystem"] = SystemAuthority.AuthorityOnly,
            ["ProjectileStepSystem"] = SystemAuthority.Both,             // guests: tracers and impact FX; their damage is drained
            ["BeamStepSystem"] = SystemAuthority.Both,
            ["ChargeBeamStepSystem"] = SystemAuthority.Both,             // WPN-019: as BeamStepSystem; guests draw it, their damage is drained
            ["ExplosionSystem"] = SystemAuthority.Both,
            ["ShieldSystem"] = SystemAuthority.Both,                     // guests: hit flashes; HP is overwritten from snapshots
            ["DamageResolveSystem"] = SystemAuthority.AuthorityOnly,
            ["ExactCellApplySystem"] = SystemAuthority.Both,             // ADR-0117 applier: guests feed it the host's cell writes
            ["DebrisEmitSystem"] = SystemAuthority.Both,                 // ADR-0117 applier
            ["ReplicaDamageDrainSystem"] = SystemAuthority.GuestOnly,
            ["IntegritySystem"] = SystemAuthority.AuthorityOnly,
            ["SplitSystem"] = SystemAuthority.AuthorityOnly,
            ["ShipDeathSystem"] = SystemAuthority.AuthorityOnly,
            ["HulkTransitionSystem"] = SystemAuthority.Both,             // ADR-0117 applier: hulk components, breach blast and sound
            ["StructuralDestroySystem"] = SystemAuthority.Both,          // ADR-0117 applier: bricks, functional entities, dissolved grids
            ["GridMassUpdateSystem"] = SystemAuthority.Both,              // guests: replica deltas request a recompute (hull bars, own-ship mass)
            ["BrickDirtyScheduleSystem"] = SystemAuthority.Both,
            ["ColliderSnapshotSystem"] = SystemAuthority.Both,
            ["GameplayEndCommandBufferSystem"] = SystemAuthority.Both,
            ["SimClockAdvanceSystem"] = SystemAuthority.Both,
            ["HostRemovalTapSystem"] = SystemAuthority.HostOnly,
            // WorldGroup (HostCaptureSystem lives here: once per frame, outside the fixed step)
            ["HostCaptureSystem"] = SystemAuthority.HostOnly,
            // WorldGroup
            ["GalaxyServicesBridgeSystem"] = SystemAuthority.AuthorityOnly,
            ["InteractionQuerySystem"] = SystemAuthority.Both,
            ["InteractionTriggerSystem"] = SystemAuthority.AuthorityOnly,   // ADR-0117 decider: every pilot's presses act on the host
            ["SalvageMarkSystem"] = SystemAuthority.Both,                // ADR-0117 derivation: salvage tint and prompt on guests
            ["SalvageReachSystem"] = SystemAuthority.Both,               // ADR-0117 derivation, per pilot
            ["BodyGridWatchSystem"] = SystemAuthority.AuthorityOnly,
            ["GridLodSystem"] = SystemAuthority.Both,
            ["WeaponVisualSyncSystem"] = SystemAuthority.Both,
            // PresentationBridgeGroup (Game.Net)
            ["GuestCommandSendSystem"] = SystemAuthority.GuestOnly,
            ["NetSendSystem"] = SystemAuthority.Session,
        };

        /// <summary>ADR-0117 §7: the decision each authority-only system owns, and how a co-op guest receives it. Every AuthorityOnly
        /// entry of <see cref="Table"/> has one (RoleSystemPolicyTests). A system that also applies consequences is split instead.</summary>
        [StaticStateOk("immutable table built once")]
        public static readonly IReadOnlyDictionary<string, string> Decisions = new Dictionary<string, string>
        {
            ["OriginRebaseSystem"] = "when the floating origin shifts; guests follow the host's origin in every snapshot",
            ["SalvageDespawnSystem"] = "that a collected wreck has finished its pull; GridDespawn",
            ["FactionStandingSystem"] = "standing and stance changes (provocation, requests); the Factions stance table",
            ["AiAnchorShiftSystem"] = "AI anchors and goals through rebases; AI state stays on the authority",
            ["AiDecisionSystem"] = "what each AI ship does; its target and command in snapshots",
            ["TargetOverrideSystem"] = "whom gauntlet turrets are told to shoot; their targets in snapshots",
            ["AiSteeringSystem"] = "how each AI ship steers; its command and pose in snapshots",
            ["FleetSystem"] = "fleet orders for escorts; through AI decisions",
            ["PlayerCombatStatusSystem"] = "how many hostiles engage each pilot, and its last hit; PilotStatus",
            ["AbilitySystem"] = "slot resync, power grants and ability presses; AbilityState with activation counts",
            ["EmergencyRepairSystem"] = "what an emergency repair rebuilds and the hull items it takes; its cells and blocks in GridDelta",
            ["SplitGraceContactSystem"] = "which split pieces may still touch their parent; poses in snapshots",
            ["ImpactEventSystem"] = "ram damage from contacts; its cells in GridDelta",
            ["RaceSystem"] = "race phase, laps, gates, places and respawns; RaceState",
            ["RacerPilotSystem"] = "how each AI racer flies; its command and pose in snapshots",
            ["MineSystem"] = "when a mine arms, triggers and detonates; the explosion and its despawn",
            ["PulseSystem"] = "which ships a pulse reaches and what it does to them; cells in GridDelta, shields in snapshots",
            ["PickupSystem"] = "which ship collects each energy canister; its despawn (stored energy is the ship's own)",
            ["MoverSystem"] = "where each moving structure is; its pose in snapshots",
            ["CoreSocketSystem"] = "which core installs in which den socket, and the den's power; CoreSocket, StationCore.Socket and DenPowered",
            ["DenPowerSystem"] = "that an unpowered den gun holds fire; WeaponControl through the AI's state",
            ["HeistDirector"] = "each heist place's phase, alarm steps and outcome; HeistState",
            ["WatchSystem"] = "how suspicious each crew ship is and which factions want it; Suspicion and Wanted",
            ["CoreTetherSystem"] = "which station-core tethers are cut, which districts go dark and when the core is free; CoreTether, District and StationCore",
            ["PortalDecideSystem"] = "which ship goes through a lane-gate portal and when the portal jams; PortalTransit records and PortalLink",
            ["MechanismSystem"] = "which mechanism rules fire and when their actions fall due; the owners' state in snapshots",
            ["DamageResolveSystem"] = "damage outcomes per cell; exact cell writes in GridDelta",
            ["IntegritySystem"] = "which islands lost their connection; SplitSystem's plans",
            ["SplitSystem"] = "how a grid splits into ships, hulks and chunks; GridSpawn and ChunkSpawn",
            ["ShipDeathSystem"] = "core loss; the HulkTransition in GridState",
            ["GalaxyServicesBridgeSystem"] = "galaxy streaming, encounters and economy services; the grids they spawn",
            ["InteractionTriggerSystem"] = "what each pilot's Interact press does; its results (salvage, notices)",
            ["BodyGridWatchSystem"] = "body core loss and depletion for the galaxy state; host-only galaxy state",
        };

        public static bool Runs(SystemAuthority authority, SimRoleKind role) => authority switch
        {
            SystemAuthority.Both => true,
            SystemAuthority.AuthorityOnly => role != SimRoleKind.Guest,
            SystemAuthority.GuestOnly => role == SimRoleKind.Guest,
            SystemAuthority.HostOnly => role == SimRoleKind.Host,
            SystemAuthority.Session => role != SimRoleKind.Solo,
            _ => true
        };

        [StaticStateOk("cleared whenever the role returns to Solo; handles are only valid for the live world")]
        static readonly Dictionary<SystemHandle, bool> soloEnabled = new();

        /// <summary>Enables and disables listed systems for <paramref name="role"/>. Solo restores each system's own previous state.</summary>
        public static void Apply(World world, SimRoleKind role)
        {
            if (world == null || !world.IsCreated) return;
            world.EntityManager.CompleteAllTrackedJobs();
            var handles = new List<(SystemHandle Handle, Type Type)>();
            using (var unmanaged = world.Unmanaged.GetAllUnmanagedSystems(Allocator.Temp))
                foreach (var handle in unmanaged) handles.Add((handle, TypeManager.GetSystemType(world.Unmanaged.GetSystemTypeIndex(handle))));
            foreach (var system in world.Systems) handles.Add((system.SystemHandle, system.GetType()));
            int changed = 0;
            foreach (var (handle, type) in handles)
            {
                if (type == null || !Table.TryGetValue(type.Name, out var authority) || authority == SystemAuthority.Both) continue;
                ref var state = ref world.Unmanaged.ResolveSystemStateRef(handle);
                bool net = authority != SystemAuthority.AuthorityOnly;   // Game.Net / replica systems are off in solo by construction
                if (role == SimRoleKind.Solo)
                {
                    bool previous = net ? false : soloEnabled.TryGetValue(handle, out var stored) ? stored : state.Enabled;
                    if (state.Enabled != previous) { state.Enabled = previous; changed++; }
                    continue;
                }
                if (!net && !soloEnabled.ContainsKey(handle)) soloEnabled[handle] = state.Enabled;
                bool run = Runs(authority, role) && (net || soloEnabled[handle]);
                if (state.Enabled != run) { state.Enabled = run; changed++; }
            }
            if (role == SimRoleKind.Solo) soloEnabled.Clear();
            GameLog.Info("Net", "role " + role + ": " + changed + " systems switched");
        }
    }
}
