using System;
using System.Collections.Generic;

using BepInEx.Configuration;
using CG.Game.Player;
using CG.Objects;
using CG.Ship.Object;
using CG.Space;
using Ectype;
using Gameplay.Power;
using Gameplay.Utilities;
using ResourceAssets;
using UnityEngine;

namespace EctypeTestHarness
{
    /// <summary>E3's value: a small class, so the count and the slots always agree.</summary>
    public sealed class Choices
    {
        public int Count;
        public List<int> Slots = new List<int>();
        public override string ToString() { return "count " + Count + " slots " + H.Join(Slots); }
    }

    /// <summary>The label a session-stat contribution carries.</summary>
    internal sealed class HarnessSource : IModifierSource
    {
        internal readonly string Name;
        internal HarnessSource(string name) { Name = name; }
        public override string ToString() { return Name; }
    }

    /// <summary>
    /// Everything the harness registers at start-up, on every client, and the bookkeeping
    /// behind "[Harness] registrations: n ok, m expected refusals, 0 unexpected".
    /// </summary>
    internal static class Registrations
    {
        internal enum State { Pending, Accepted, Refused }

        internal sealed class Record
        {
            internal string Name;
            internal bool ExpectRefusal;
            internal Func<State> Check;
            internal string Detail;
        }

        internal static readonly List<Record> Records = new List<Record>();
        private static int _mark;

        // Values the buttons read and write.
        internal static HostValue<float> ArrivalSpread;
        internal static ConfigEntry<float> ArrivalSpreadEntry;
        internal static HostRoomValue<Choices> ChoicesValue;
        internal static HostRoomValue<int> PairA, PairB;
        internal static HostRoomValue<float> HullFactor, CharHpFactor;
        internal static HostRoomValue<bool> Reach;
        internal static MutatorHandle Surge, VanillaCopy;
        internal static ContentHandle Heatsink, Terminal;
        internal static int SessionCounter;
        internal static bool SessionContributionOn;   // F2
        internal static readonly HarnessSource F2Source = new HarnessSource("Harness F2");

        private static Record Add(string name, bool expectRefusal, Func<State> check)
        {
            Record r = new Record { Name = name, ExpectRefusal = expectRefusal, Check = check };
            Records.Add(r);
            return r;
        }

        /// <summary>Accepted once the framework logged "'key' registered", refused once it
        /// logged a line naming the key with "not registered" or "refused".</summary>
        private static State FromLog(string key)
        {
            FrameworkLogWatch w = FrameworkLogWatch.Instance;
            if (w.Find(_mark, "'" + key + "'", "not registered") != null ||
                w.Find(_mark, "'" + key + "'", "refused") != null) return State.Refused;
            return w.Find(_mark, "'" + key + "' registered") != null ? State.Accepted : State.Pending;
        }

        private static State FromHandle(ContentState s)
        {
            return s == ContentState.Registered ? State.Accepted : s == ContentState.Failed ? State.Refused : State.Pending;
        }

        internal static void RegisterAll(ConfigFile config)
        {
            _mark = FrameworkLogWatch.Instance.Mark;
            if (!Plugin.Skips("statuses")) Statuses.RegisterTemplates();
            if (!Plugin.Skips("values")) RegisterValues(config);
            if (!Plugin.Skips("contributions")) RegisterContributions();
            if (!Plugin.Skips("mutators")) RegisterMutators();
            if (!Plugin.Skips("stats")) RegisterStatsFiles();
            Add("role " + Ids.RoleId + " (H2)", false,
                () => RoleRegistry.IsAvailableInRoom(Ids.RoleId) ? State.Accepted
                    : FrameworkLogWatch.Instance.Find(0, Ids.RoleId, "reject") != null ? State.Refused : State.Pending);
            if (Plugin.Skips("content")) return;
            Content.Queue();
            Add("content Harness Heatsink (G1)", false, () => Heatsink == null ? State.Pending : FromHandle(Heatsink.State));
            Add("content Harness Terminal (G2)", false, () => Terminal == null ? State.Pending : FromHandle(Terminal.State));
        }

        internal static void AddStatus(string key, string what)
        {
            Add("status " + key + " (" + what + ")", false, () => FromLog(key));
        }

        private static void RegisterValues(ConfigFile config)
        {
            // E1: a session data key whose host value counts the sessions this host started.
            bool e1 = SessionData.Register<int>(Ids.SessionCounter,
                () => ++SessionCounter,
                v => H.Safe("E1 apply", () => H.Log("E1 applied " + v + " (session " + SessionData.SessionId + ")")),
                new SessionDataOptions { MaxBytes = 64 });
            Add("session data " + Ids.SessionCounter + " (E1)", false, () => e1 ? State.Accepted : State.Refused);

            // E2: the harness's own config entry, read as the host's value.
            ArrivalSpreadEntry = config.Bind("General", "ArrivalSpread", 450f,
                "E2: a host value. The host's E2 buttons change it; every client reads the host's.");
            ArrivalSpread = SessionData.HostValue(ArrivalSpreadEntry);
            string e2Key = ArrivalSpread.Key;
            ArrivalSpread.Changed += v => H.Safe("E2 Changed", () =>
                H.Log("E2 ArrivalSpread now " + H.F(v) + " (" + ArrivalSpread.Source + ", " +
                      (ArrivalSpread.IsFromHost ? "the host's" : "this client's own config") + ")"));
            Add("host value " + e2Key + " (E2)", false, () =>
                FrameworkLogWatch.Instance.Find(_mark, "host value '" + e2Key + "'", "local config only") != null
                    ? State.Refused : State.Accepted);

            // E3: one host room value of a small class.
            ChoicesValue = SessionData.HostRoomValue(Ids.Choices, new Choices(), 1024);
            ChoicesValue.Changed += v => H.Safe("E3 Changed", () => H.Log("E3 changed " + v));
            AddRoomValue(Ids.Choices, "E3");

            // E4: two values a host sets in one frame; a client's handler sees both.
            PairA = SessionData.HostRoomValue(Ids.PairA, 0, 64);
            PairB = SessionData.HostRoomValue(Ids.PairB, 0, 64);
            PairA.Changed += v => H.Safe("E4 Changed", () => E4Changed("a"));
            PairB.Changed += v => H.Safe("E4 Changed", () => E4Changed("b"));
            AddRoomValue(Ids.PairA, "E4");
            AddRoomValue(Ids.PairB, "E4");

            // F5, F6, F7: the values the lasting contributions read.
            HullFactor = SessionData.HostRoomValue(Ids.HullFactor, 1f, 64);
            CharHpFactor = SessionData.HostRoomValue(Ids.CharHpFactor, 1f, 64);
            Reach = SessionData.HostRoomValue(Ids.Reach, false, 64);
            AddRoomValue(Ids.HullFactor, "F5");
            AddRoomValue(Ids.CharHpFactor, "F6");
            AddRoomValue(Ids.Reach, "F7");

            // F2: the host contributes in Opening while the toggle is on.
            SessionStats.Opening += () => H.Safe("F2 Opening", () =>
            {
                if (!SessionContributionOn) return;
                int id = ModStats.Id(Ids.SupplyDropInterval);
                bool ok = SessionStats.Contribute(id, new FloatModifier(-0.5f, ModifierType.AdditiveMultiplier), F2Source);
                H.Log("F2 contributed SupplyDropInterval -50% in Opening -> " + ok);
            });
        }

        private static void AddRoomValue(string key, string what)
        {
            Add("host room value " + key + " (" + what + ")", false, () =>
                FrameworkLogWatch.Instance.Find(_mark, "host room value '" + key + "' refused") != null ||
                FrameworkLogWatch.Instance.Find(_mark, "host room value '" + key + "' not registered") != null
                    ? State.Refused : State.Accepted);
        }

        private static void E4Changed(string which)
        {
            int a = PairA.Value, b = PairB.Value;
            if (!Photon.Pun.PhotonNetwork.InRoom)
            {
                // Leaving the room resets every host room value to its default.
                H.Log("E4 handler (" + which + " reset on leaving the room) a=" + a + " b=" + b);
                return;
            }
            if (Photon.Pun.PhotonNetwork.IsMasterClient)
            {
                // The host's handler runs inside its own Set, before the other value is set.
                H.Log("E4 handler on the host (" + which + " set) a=" + a + " b=" + b);
                return;
            }
            H.Verdict("E4 handler (" + which + " changed) a=" + a + " b=" + b + " -> " +
                      (a == b ? "both in" : "one in"), a == b, "both values in when the handler runs");
        }

        private static void RegisterContributions()
        {
            RegisterContribution(Ids.HullFactor, StatTarget.PlayerShip, "MaxHitPoints",
                _ => HullFactor.Value != 1f && HullFactor.Value > 0f ? HullFactor.Value : (float?)null, "F5");
            RegisterContribution(Ids.CharHpFactor, StatTarget.Character, "MaxHitPoints",
                _ => CharHpFactor.Value != 1f && CharHpFactor.Value > 0f ? CharHpFactor.Value : (float?)null, "F6");
            RegisterContribution(Ids.Reach, StatTarget.Character, FrameworkStats.MeleeReach,
                _ => Reach.Value ? 1.2f : (float?)null, "F7");

            HullFactor.Changed += v => H.Safe("F5 Changed", () => Stats.RefreshHull(v));
            CharHpFactor.Changed += v => H.Safe("F6 Changed", () => Stats.RefreshCharacterHp(v));
            Reach.Changed += v => H.Safe("F7 Changed", () =>
            {
                int n = StatContributions.Refresh(Ids.Reach);
                H.Log("F7 Reach " + (v ? "1.2x" : "off") + " refreshed on " + n + " target(s); MeleeReach here " +
                      H.F(ModStats.Get(StatCollectionKind.Character, FrameworkStats.MeleeReach)));
            });
        }

        private static void RegisterContribution(string id, StatTarget target, string stat,
                                                 Func<OrbitObject, float?> amount, string what)
        {
            bool ok = StatContributions.Register(new StatContribution
            {
                Id = id,
                Target = target,
                Stat = stat,
                Kind = SessionStatModifierKind.Factor,
                Amount = amount,
                Source = "Ectype Test Harness " + what,
            });
            Add("stat contribution " + id + " (" + what + ")", false, () => ok ? State.Accepted : State.Refused);
        }

        private static void RegisterMutators()
        {
            MutatorSpec spec = new MutatorSpec
            {
                Owner = Ids.Guid,
                Key = "surge",
                DisplayName = "Harness Surge",
                Description = "Test harness: hostile spawn groups are half again as large.",
            };
            spec.Effects.Add(new SessionStatEffect
            {
                Stat = "ectype/HostileSpawnScale", Kind = SessionStatModifierKind.Factor, Amount = 1.5f,
            });
            Surge = SessionStatMutators.Register(spec);
            Add("mutator Harness Surge (F8)", false, () => FromHandle(Surge.State));
            // The second mutator copies a vanilla mutator's GUID, which exists only once the
            // game's tables have loaded; Content's driver registers it then.
            Add("mutator with a vanilla GUID (F8)", true, () => VanillaCopy == null ? State.Pending : FromHandle(VanillaCopy.State));
        }

        /// <summary>F8's second mutator, registered once the mutator container holds a vanilla
        /// mutator to copy the GUID of.</summary>
        internal static bool TryRegisterVanillaCopy()
        {
            if (VanillaCopy != null) return true;
            MutatorContainer container = MutatorContainer.Instance;
            if (container == null) return false;
            MutatorDef vanilla = null;
            foreach (MutatorDef d in container.AssetDescriptions)
                if (d != null && (object)d.Ref != null && !d.Ref.IsRuntime) { vanilla = d; break; }
            if (vanilla == null) return false;
            MutatorSpec spec = new MutatorSpec
            {
                Owner = Ids.Guid,
                Key = "vanilla-guid-copy",
                Guid = vanilla.AssetGuid.AsHex(),
                DisplayName = "Harness Vanilla Copy",
                Description = "Test harness: must be refused, its GUID is a vanilla mutator's.",
            };
            spec.Effects.Add(new SessionStatEffect
            {
                Stat = "ectype/HostileSpawnScale", Kind = SessionStatModifierKind.Factor, Amount = 1.1f,
            });
            VanillaCopy = SessionStatMutators.Register(spec);
            H.Log("F8 registered the vanilla-GUID mutator with " + spec.Guid + " -> " + VanillaCopy.State);
            return true;
        }

        private static void RegisterStatsFiles()
        {
            Add("stats file harness.ectype-stats.json (owner " + Ids.Guid + ")", false, () =>
                ModStats.IsDeclared(Ids.SupplyDropInterval) ? State.Accepted
                    : FrameworkLogWatch.Instance.Find(0, "mod stats:", "harness.ectype-stats.json", "rejected") != null
                        ? State.Refused : State.Pending);
            Add("stats file harness-fleet-owner.ectype-stats.json (owner fleet)", true, () =>
                ModStats.IsDeclared("fleet/HarnessBogus") ? State.Accepted
                    : FrameworkLogWatch.Instance.Find(0, "mod stats:", "harness-fleet-owner", "rejected") != null
                        ? State.Refused : State.Pending);
        }

        /// <summary>Counts, or null while any record is still pending.</summary>
        internal static string Summary(bool final)
        {
            int ok = 0, expected = 0, unexpected = 0, pending = 0;
            List<string> odd = new List<string>();
            foreach (Record r in Records)
            {
                State s;
                try { s = r.Check(); } catch (Exception e) { s = State.Refused; r.Detail = e.Message; }
                if (s == State.Pending)
                {
                    if (!final) { pending++; continue; }
                    unexpected++; odd.Add(r.Name + " still pending");
                }
                else if (s == State.Accepted && !r.ExpectRefusal) ok++;
                else if (s == State.Refused && r.ExpectRefusal) expected++;
                else { unexpected++; odd.Add(r.Name + (s == State.Accepted ? " accepted, expected refused" : " refused")); }
            }
            if (pending > 0) return null;
            return ok + " ok, " + expected + " expected refusals, " + unexpected + " unexpected" +
                   (odd.Count > 0 ? ": " + string.Join("; ", odd.ToArray()) : "");
        }

        internal static void Dump()
        {
            foreach (Record r in Records)
            {
                State s;
                try { s = r.Check(); } catch { s = State.Refused; }
                H.Log("S1 registration " + r.Name + ": " + s + (r.ExpectRefusal ? " (refusal expected)" : "") +
                      (r.Detail != null ? " " + r.Detail : ""));
            }
        }
    }
}
