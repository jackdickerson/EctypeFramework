using System.Collections.Generic;

using CG.Game.Player;
using CG.Objects;
using CG.Ship.Object;
using Ectype;
using ResourceAssets;
using Gameplay.Utilities;
using Photon.Pun;
using UnityEngine.InputSystem;

namespace EctypeTestHarness
{
    /// <summary>Tab A: identifiers that break the rule on purpose. The ids here are the only
    /// ones in the harness that do not read "&lt;plugin GUID&gt;/&lt;name&gt;".</summary>
    internal static class Identifiers
    {
        // A1: refused by the APIs released after the rule.
        private const string BadGate = "testharness-gate";                 // no '/'
        private const string BadSessionKey = "testharness/session-key";    // no loaded plugin has that GUID
        private const string BadRoomValue = "/room-value";                 // no GUID before the '/'
        private const string BadContribution = "harness.contribution";     // no '/'
        private const string BadMutatorOwner = "testharness";              // not a loaded plugin's GUID

        // A2: warned, and still registered, by the APIs released before the rule.
        private static readonly string OldStatus = Plugin.PLUGIN_GUID + ".old-status";
        private static readonly string OldTimed = Plugin.PLUGIN_GUID + ".old-timed";
        private static readonly string OldHud = "harness-old-button";
        private const string OldLootOwner = "testharness";

        private static HudAbilityBar.Handle _hud;

        internal static void A1()
        {
            FrameworkLogWatch w = FrameworkLogWatch.Instance;
            int mark = w.Mark;
            List<string> results = new List<string>();
            int refused = 0;

            bool gate = InteractionGate.Register(BadGate, q => Refusal.Allowed);
            if (gate) InteractionGate.Unregister(BadGate);
            results.Add("gate '" + BadGate + "' " + (gate ? "ACCEPTED" : "refused"));
            if (!gate) refused++;

            bool key = SessionData.Register<int>(BadSessionKey, () => 1, v => { });
            results.Add("session data '" + BadSessionKey + "' " + (key ? "ACCEPTED" : "refused"));
            if (!key) refused++;

            HostRoomValue<int> room = SessionData.HostRoomValue(BadRoomValue, 0);
            bool roomRefused = w.Find(mark, "host room value '" + BadRoomValue + "' refused") != null ||
                               (PhotonNetwork.IsMasterClient && !room.CanSet);
            results.Add("host room value '" + BadRoomValue + "' " + (roomRefused ? "refused" : "ACCEPTED"));
            if (roomRefused) refused++;

            bool contribution = StatContributions.Register(new StatContribution
            {
                Id = BadContribution, Target = StatTarget.PlayerShip, Stat = "MaxHitPoints",
                Kind = SessionStatModifierKind.Factor, Amount = _ => null, Source = "harness A1",
            });
            if (contribution) StatContributions.Unregister(BadContribution);
            results.Add("stat contribution '" + BadContribution + "' " + (contribution ? "ACCEPTED" : "refused"));
            if (!contribution) refused++;

            MutatorSpec spec = new MutatorSpec { Owner = BadMutatorOwner, Key = "bad-owner", DisplayName = "Harness Bad Owner" };
            spec.Effects.Add(new SessionStatEffect { Stat = "ectype/HostileSpawnScale", Kind = SessionStatModifierKind.Factor, Amount = 1.2f });
            MutatorHandle m = SessionStatMutators.Register(spec);
            bool mutatorRefused = m != null && m.State == ContentState.Failed;
            results.Add("mutator owner '" + BadMutatorOwner + "' " + (mutatorRefused ? "refused (" + m.Reason + ")" : "ACCEPTED " + (m != null ? m.State.ToString() : "null")));
            if (mutatorRefused) refused++;

            H.Verdict("A1 bad ids -> " + string.Join("; ", results.ToArray()) + "; " + refused + " of 5 refused",
                      refused == 5, "all five refused");
        }

        private static bool Warned(string id)
        {
            return FrameworkLogWatch.Instance.Find(0, "'" + id + "' does not follow the identifier rule") != null;
        }

        internal static void A2()
        {
            List<string> results = new List<string>();
            int ok = 0;

            EnemyStatuses.Register(new EnemyStatusDef(OldStatus) { DisplayName = "Harness Old Status", ShowMarker = false });
            bool statusOk = FrameworkLogWatch.Instance.Find(0, "status '" + OldStatus + "' registered") != null;
            results.Add("enemy status '" + OldStatus + "' " + (statusOk ? "registered" : "NOT REGISTERED") + (Warned(OldStatus) ? ", warned" : ", NO WARNING"));
            if (statusOk && Warned(OldStatus)) ok++;

            Player me = Targets.Me;
            StatTagCollection target = me != null ? me.Stats : SessionStats.Collection;
            if (target != null)
            {
                TimedStatContribution t = TimedStatContributions.Start(OldTimed, target, FrameworkStats.MotorAcceleration,
                    ModifierType.AdditiveMultiplier, TimedStatContributions.LinearDecay(0.01f), 5f, PhotonNetwork.ServerTimestamp,
                    null, "harness A2");
                bool timedOk = t != null && t.Active;
                results.Add("timed contribution '" + OldTimed + "' " + (timedOk ? "started" : "NOT STARTED") + (Warned(OldTimed) ? ", warned" : ", NO WARNING"));
                if (timedOk && Warned(OldTimed)) ok++;
            }
            else results.Add("timed contribution: no stat collection here (press A2 in a session)");

            if (_hud == null)
                _hud = HudAbilityBar.Register(new HudButtonSpec
                {
                    Id = OldHud, Order = 99, Key = () => Key.None, Fill = () => 0f, Visible = () => false,
                });
            results.Add("HUD button '" + OldHud + "' " + (_hud != null ? "registered" : "NOT REGISTERED") + (Warned(OldHud) ? ", warned" : ", NO WARNING"));
            if (_hud != null && Warned(OldHud)) ok++;

            bool loot = LootTables.Register(new LootDrop
            {
                Owner = OldLootOwner,
                Item = new GUIDUnion(Ids.HeatsinkGuid),
                Rarity = LootTables.ToLootRarity(RarityType.Common),
                IsAnchor = LootTables.AnyCarryableTagged("Carryable_WeaponMod"),
                Gate = () => false,   // registered, never rolled
            });
            results.Add("loot drop owner '" + OldLootOwner + "' " + (loot ? "registered" : "NOT REGISTERED") + (Warned(OldLootOwner) ? ", warned" : ", NO WARNING"));
            if (loot && Warned(OldLootOwner)) ok++;

            H.Verdict("A2 old-style ids -> " + string.Join("; ", results.ToArray()) + "; " + ok + " of 4 registered with a warning",
                      ok == 4, "all four registered, each with its warning");
        }
    }
}
