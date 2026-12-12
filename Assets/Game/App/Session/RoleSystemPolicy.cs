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
            ["GridSpawnSystem"] = SystemAuthority.Both,
            ["GridSpawnBodyInitSystem"] = SystemAuthority.Both,
            ["ReplicaApplySystem"] = SystemAuthority.GuestOnly,
            // GameplayPrePhysicsGroup and its subgroups
            ["RemotePilotReceiveSystem"] = SystemAuthority.HostOnly,
            ["RemotePilotApplySystem"] = SystemAuthority.HostOnly,
            ["AbilitySlotApplySystem"] = SystemAuthority.Both,           // ADR-0117 applier: guests feed it the host's slot decisions
            ["ColliderSwapSystem"] = SystemAuthority.Both,
            ["GridBodyInitSystem"] = SystemAuthority.Both,
            ["ReplicaBodySyncSystem"] = SystemAuthority.GuestOnly,
            // PhysicsSimulationGroup
            ["SplitGraceContactSystem"] = SystemAuthority.AuthorityOnly,
            // GameplayPostPhysicsGroup
            ["DamageStreamsSystem"] = SystemAuthority.Both,
            ["ImpulseApplySystem"] = SystemAuthority.Both,               // ADR-0117 applier: damage and requested impulses
            ["ExternalPushFeedbackSystem"] = SystemAuthority.Both,       // HAZ-005: camera-shake events from this machine's applied pushes
            ["ImpactEventSystem"] = SystemAuthority.AuthorityOnly,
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
            ["GridLodSystem"] = SystemAuthority.Both,
            // PresentationBridgeGroup (Game.Net)
            ["GuestCommandSendSystem"] = SystemAuthority.GuestOnly,
            ["NetSendSystem"] = SystemAuthority.Session,
        };

        /// <summary>ADR-0117 §7: the decision each authority-only system owns, and how a co-op guest receives it. Every AuthorityOnly
        /// entry of <see cref="Table"/> has one (RoleSystemPolicyTests). A system that also applies consequences is split instead.</summary>
        [StaticStateOk("immutable table built once")]
        public static readonly IReadOnlyDictionary<string, string> Decisions = new Dictionary<string, string>
        {
            ["SplitGraceContactSystem"] = "which split pieces may still touch their parent; poses in snapshots",
            ["ImpactEventSystem"] = "ram damage from contacts; its cells in GridDelta",
            ["DamageResolveSystem"] = "damage outcomes per cell; exact cell writes in GridDelta",
            ["IntegritySystem"] = "which islands lost their connection; SplitSystem's plans",
            ["SplitSystem"] = "how a grid splits into ships, hulks and chunks; GridSpawn and ChunkSpawn",
            ["ShipDeathSystem"] = "core loss; the HulkTransition in GridState",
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
