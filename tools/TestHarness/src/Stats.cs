using System.Collections.Generic;

using CG.Game.Player;
using CG.Space;
using Ectype;
using Gameplay.Utilities;
using Photon.Pun;
using UnityEngine;

namespace EctypeTestHarness
{
    /// <summary>Tab F: declared stats, session contributions and the lasting contributions.</summary>
    internal static class Stats
    {
        private static readonly HarnessSource F3Source = new HarnessSource("Harness F3");
        private static readonly HarnessSource F4Source = new HarnessSource("Harness F4");
        private static readonly HashSet<int> SeenShips = new HashSet<int>();
        private static int _topologyStamp = -1;
        private static Player _watched;
        private static bool _watchedDead;
        private static float _healthLogAt = -1f;

        internal static void F1()
        {
            Read("F1 character", StatCollectionKind.Character, Ids.ProbeField, FrameworkStats.MeleeDamage,
                 FrameworkStats.MeleeCooldown, FrameworkStats.MeleeReach);
            Read("F1 ship", StatCollectionKind.Ship, Ids.ShipProbe, FrameworkStats.AntiPersonnelDamage);
            Read("F1 session", StatCollectionKind.Session, Ids.SupplyDropInterval, FrameworkStats.HostileSpawnScale);
            float scale = ModStats.Get(StatCollectionKind.Session, FrameworkStats.HostileSpawnScale);
            H.Log("F1 HostileSpawnScale " + H.F(scale) + " (session " + SessionStats.SessionId + ", Harness Surge active " +
                  (Registrations.Surge != null && SessionStatMutators.IsActive(Registrations.Surge.Guid)) + ")");
        }

        private static void Read(string what, StatCollectionKind kind, params string[] names)
        {
            List<string> parts = new List<string>();
            bool present = ModStats.LocalCollection(kind) != null;
            foreach (string n in names)
            {
                float v;
                bool held = ModStats.TryGet(kind, n, out v);
                parts.Add(n + "=" + H.F(v) + (held ? "" : " (base)"));
            }
            H.Log(what + (present ? "" : " (no collection)") + ": " + string.Join(", ", parts.ToArray()));
        }

        internal static void F2()
        {
            Registrations.SessionContributionOn = !Registrations.SessionContributionOn;
            H.Log("F2 session contribution " + (Registrations.SessionContributionOn ? "on" : "off") +
                  ": the host contributes SupplyDropInterval -50% in SessionStats.Opening at the next session");
        }

        private static void Contribute(string id, HarnessSource source)
        {
            bool master = PhotonNetwork.IsMasterClient || !PhotonNetwork.InRoom;
            bool ok = SessionStats.Contribute(ModStats.Id(Ids.SupplyDropInterval),
                                              new FloatModifier(-0.1f, ModifierType.AdditiveMultiplier), source);
            float now = ModStats.Get(StatCollectionKind.Session, Ids.SupplyDropInterval);
            if (master)
                H.Log(id + " Contribute SupplyDropInterval -10% mid-session on the host -> " + ok + ", here now " + H.F(now));
            else
                H.Verdict(id + " Contribute on a client -> " + ok + ", here " + H.F(now), !ok, "false on a client");
        }

        internal static void F3() { Contribute("F3", F3Source); }
        internal static void F4() { Contribute("F4", F4Source); }

        private static void SetFactor(string id, HostRoomValue<float> value, float factor)
        {
            bool ok = value.Set(factor);
            H.Verdict(id + " factor " + H.F(factor) + "x -> Set " + ok, ok == PhotonNetwork.IsMasterClient,
                      PhotonNetwork.IsMasterClient ? "true on the host" : "false on a client");
        }

        internal static void F5(float factor) { SetFactor("F5", Registrations.HullFactor, factor); }
        internal static void F6(float factor) { SetFactor("F6", Registrations.CharHpFactor, factor); }

        internal static void F7()
        {
            bool ok = Registrations.Reach.Set(!Registrations.Reach.Value);
            H.Verdict("F7 Reach " + (Registrations.Reach.Value ? "1.2x" : "off") + " -> Set " + ok, ok == PhotonNetwork.IsMasterClient,
                      PhotonNetwork.IsMasterClient ? "true on the host" : "false on a client");
        }

        /// <summary>F5's Changed: each ship's maximum before and after the refresh.</summary>
        internal static void RefreshHull(float factor)
        {
            Dictionary<PlayerControlledShip, float> before = new Dictionary<PlayerControlledShip, float>();
            foreach (PlayerControlledShip s in Topology.Ships)
                if (s != null) before[s] = s.MaxHitPointsValue;
            int n = StatContributions.Refresh(Ids.HullFactor);
            H.Log("F5 hull factor now " + H.F(factor) + "x, refreshed on " + n + " target(s)");
            foreach (KeyValuePair<PlayerControlledShip, float> kv in before)
            {
                PlayerControlledShip s = kv.Key;
                float? cur = StatContributions.Current(s, Ids.HullFactor);
                H.Log("F5 ship " + Topology.ShipNumberOf(s) + " MaxHitPoints " + H.F(kv.Value) + " -> " + H.F(s.MaxHitPointsValue) +
                      " (current " + H.F(s.HitPoints) + ", contribution " + (cur.HasValue ? H.F(cur.Value) : "none") + ")");
            }
        }

        /// <summary>F6's Changed: refresh, then this player's health one frame later, once the
        /// game's handler has moved the attribute's maximum.</summary>
        internal static void RefreshCharacterHp(float factor)
        {
            int n = StatContributions.Refresh(Ids.CharHpFactor);
            H.Log("F6 character max HP factor now " + H.F(factor) + "x, refreshed on " + n + " target(s)");
            Scheduler.After(0.1f, "F6", LogHealth);
        }

        internal static void LogHealth()
        {
            Player me = Targets.Me;
            if (me == null) { H.Log("F6 no character"); return; }
            CustomCharacterHealth health = me.GetComponentInChildren<CustomCharacterHealth>();
            float? cur = StatContributions.Current(me, Ids.CharHpFactor);
            H.Log("F6 health max " + (health != null ? H.F(health.MaxHitPointsValue) : "?") + " current " +
                  (health != null ? H.F(health.HitPoints()) : "?") + " (MaxHitPoints stat " + H.F(me.MaxHitPointsValue) +
                  ", contribution " + (cur.HasValue ? H.F(cur.Value) : "none") + (me.IsDead ? ", dead" : "") + ")");
        }

        /// <summary>Every frame: each ship's hull the first time Topology names it, and this
        /// player's health 1 s and 3 s after a spawn or a revival.</summary>
        internal static void Update()
        {
            int stamp = Topology.Stamp;
            if (stamp != _topologyStamp)
            {
                _topologyStamp = stamp;
                foreach (PlayerControlledShip s in Topology.Ships)
                {
                    if (s == null || !SeenShips.Add(s.GetInstanceID())) continue;
                    PlayerControlledShip ship = s;
                    H.Log("F5 ship " + Topology.ShipNumberOf(ship) + " spawned at " + H.F(ship.HitPoints) + "/" +
                          H.F(ship.MaxHitPointsValue) + " (hull factor " + H.F(Registrations.HullFactor.Value) + "x)");
                    Scheduler.After(3f, "F5", () =>
                    {
                        if (ship != null)
                            H.Log("F5 ship " + Topology.ShipNumberOf(ship) + " 3 s after spawn " + H.F(ship.HitPoints) + "/" +
                                  H.F(ship.MaxHitPointsValue));
                    });
                }
            }

            Player me = Targets.Me;
            if (me != _watched)
            {
                _watched = me;
                _watchedDead = me != null && me.IsDead;
                if (me != null) _healthLogAt = Time.unscaledTime + 1f;
            }
            else if (me != null)
            {
                bool dead = me.IsDead;
                if (_watchedDead && !dead) _healthLogAt = Time.unscaledTime + 1f;
                _watchedDead = dead;
            }
            if (_healthLogAt > 0f && Time.unscaledTime >= _healthLogAt)
            {
                _healthLogAt = -1f;
                LogHealth();
                // A revival can read near zero at 1 s and be healed full on the game's next
                // tick; the second reading is the one row 1.22 judges.
                Scheduler.After(2f, "F6", LogHealth);
            }
        }

        internal static void Dump()
        {
            F1();
            H.Log("S1 F2 " + Registrations.SessionContributionOn + ", F5 " + H.F(Registrations.HullFactor.Value) + "x, F6 " +
                  H.F(Registrations.CharHpFactor.Value) + "x, F7 " + Registrations.Reach.Value + ", Surge " +
                  (Registrations.Surge != null ? Registrations.Surge.State + " " + Registrations.Surge.Guid.AsHex() : "none") +
                  ", vanilla copy " + (Registrations.VanillaCopy != null ? Registrations.VanillaCopy.State + " (" + Registrations.VanillaCopy.Reason + ")" : "not yet"));
            foreach (PlayerControlledShip s in Topology.Ships)
                if (s != null)
                    H.Log("S1 ship " + Topology.ShipNumberOf(s) + " hull " + H.F(s.HitPoints) + "/" + H.F(s.MaxHitPointsValue));
            LogHealth();
        }
    }
}
