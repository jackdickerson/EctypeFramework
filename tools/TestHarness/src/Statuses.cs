using System;
using System.Collections.Generic;

using CG.Game.Player;
using CG.Space;
using Ectype;
using ExitGames.Client.Photon;
using Gameplay.Power;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace EctypeTestHarness
{
    /// <summary>Tab B: enemy statuses on space objects and parts. The templates, their
    /// callbacks (which log on every client) and the buttons.</summary>
    internal static class Statuses
    {
        private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>();
        private static readonly List<string> AllKeys = new List<string>();

        private sealed class Held { internal PowerDrain Drain; internal Func<bool, bool, bool> RefuseOn; internal bool WasOn; }
        private static readonly Dictionary<StatusPart, Held> HeldOff = new Dictionary<StatusPart, Held>();
        private static readonly List<StatusInstance> Rows = new List<StatusInstance>();

        private static StatusPart _lastSabotaged;
        private static bool _hasLastSabotaged;
        private static StatusPart _reapplyInRemoval;
        private static bool _reapplyArmed;

        internal static string B9TeamText = "";

        private static string Label(string key)
        {
            string l;
            return Labels.TryGetValue(key, out l) ? l : key;
        }

        private static string Describe(StatusInstance s)
        {
            if (s.IsPart)
            {
                PowerDrain d = s.Part.Resolve<PowerDrain>();
                return "part " + s.Part + " " + H.Name(d);
            }
            return H.Name(s.Target);
        }

        private static EnemyStatusDef Logged(EnemyStatusDef def, string label)
        {
            Labels[def.Key] = label;
            AllKeys.Add(def.Key);
            Action<StatusInstance> applied = def.OnInstanceApplied;
            Action<StatusInstance> removed = def.OnInstanceRemoved;
            def.OnInstanceApplied = s => H.Safe(label + " OnInstanceApplied", () =>
            {
                H.Log(label + " " + (s.Created ? "applied" : "instance applied") + " on " + Describe(s) + " tag " + s.Tag +
                      (s.Created ? " created" : "") + ", stacks " + s.Stacks + ", " + H.F(s.RemainingSeconds) + " s left");
                if (applied != null) applied(s);
            });
            def.OnInstanceRemoved = s => H.Safe(label + " OnInstanceRemoved", () =>
            {
                H.Log(label + " ended on " + Describe(s) + " tag " + s.Tag + " (frame " + Time.frameCount + ")");
                if (removed != null) removed(s);
            });
            EnemyStatuses.Register(def);
            Registrations.AddStatus(def.Key, label);
            return def;
        }

        internal static void RegisterTemplates()
        {
            Logged(new EnemyStatusDef(Ids.HostileSlow)
            {
                DisplayName = "Harness Slow",
                Stance = StatusStance.Hostile,
                MarkerText = "SLOW",
            }.AddStat("MaxFlightSpeed", "percent", -0.5f), "B1");

            Logged(new EnemyStatusDef(Ids.Friendly)
            {
                DisplayName = "Harness Friendly",
                Stance = StatusStance.Friendly,
                MarkerText = "FRIEND",
            }, "B3");

            Logged(new EnemyStatusDef(Ids.Volley)
            {
                DisplayName = "Harness Volley",
                CoalesceMs = 150,
                MaxStacks = 10,
                MarkerText = "VOLLEY",
            }, "B5");

            Logged(new EnemyStatusDef(Ids.Suspend)
            {
                DisplayName = "Harness Suspend",
                Stance = StatusStance.Hostile,
                SuspendsAbilities = true,
                MarkerText = "SUSPENDED",
            }, "B8");

            for (int team = 0; team < Ids.DoorKeys; team++)
                Logged(new EnemyStatusDef(Ids.DoorAccess(team))
                {
                    DisplayName = "Harness Door Access " + team,
                    Stance = StatusStance.MasterOnly,
                    ShowMarker = false,
                }, "B9");

            Logged(new EnemyStatusDef(Ids.Sabotage)
            {
                DisplayName = "Harness Sabotage",
                Stance = StatusStance.MasterOnly,
                ShowMarker = false,
                OnInstanceApplied = SabotageApplied,
                OnInstanceRemoved = SabotageRemoved,
            }, "B10");

            Logged(new EnemyStatusDef(Ids.Tagged)
            {
                DisplayName = "Harness Tagged",
                CoalesceMs = 150,
                MaxStacks = 10,
                MarkerText = "TAGGED",
            }, "B14");

            Logged(new EnemyStatusDef(Ids.TargetForce)
            {
                DisplayName = "Harness Target Force",
                Visibility = StatusVisibility.TargetForce,
                MarkerText = "WARNING",
            }, "B15");

            Characters.RegisterTemplates();
        }

        private static void SabotageApplied(StatusInstance s)
        {
            if (!s.Created || !s.IsPart) return;
            PowerDrain drain = s.Part.Resolve<PowerDrain>();
            if (drain == null) { H.Log("B10 no PowerDrain at " + s.Part + " on this client"); return; }
            Held held = new Held { Drain = drain, RefuseOn = (was, now) => !now, WasOn = drain.IsOn.Value };
            drain.IsOn.ChangeValidators.Add(held.RefuseOn);
            HeldOff[s.Part] = held;
            H.Log("B10 validator added on " + H.Name(drain));
            if (drain.photonView != null && drain.photonView.IsMine)
            {
                drain.IsOn.ForceChange(false);
                H.Log("B10 switched " + H.Name(drain) + " off as its owner");
            }
        }

        private static void SabotageRemoved(StatusInstance s)
        {
            Held held;
            if (HeldOff.TryGetValue(s.Part, out held))
            {
                HeldOff.Remove(s.Part);
                if (held.Drain != null) held.Drain.IsOn.ChangeValidators.Remove(held.RefuseOn);
                H.Log("B10 validator removed on " + H.Name(held.Drain) + " (frame " + Time.frameCount + ")");
                // An AutoPowerOn drain (clone tube, engines) has no switch the crew can use and the
                // game only powers it on when its connection changes, so the owner puts back what
                // the forced switch-off took away.
                if (held.WasOn && held.Drain != null && held.Drain.photonView != null && held.Drain.photonView.IsMine)
                {
                    held.Drain.IsOn.RequestChange(true);
                    H.Log("B10 switched " + H.Name(held.Drain) + " back on as its owner -> on " + held.Drain.IsOn.Value);
                }
            }
            Rows.Clear();
            EnemyStatuses.GetActive(Rows, Ids.Sabotage);
            H.Log("B11 GetActive inside the removal callback: " + Rows.Count + " sabotage status(es) live");
            if (_reapplyArmed && s.Part.Equals(_reapplyInRemoval))
            {
                _reapplyArmed = false;
                StatusRefusal r = EnemyStatuses.TryApply(s.Part, Ids.Sabotage, 20f, 0);
                H.Log("B13 re-applied inside OnInstanceRemoved -> " + r);
            }
        }

        // ---- buttons ----------------------------------------------------------------------

        private static string RefusalLine(string id, string what, OrbitObject target, StatusRefusal r, StatusRefusal expected)
        {
            return id + " " + what + " on " + H.Name(target) + " -> " + r;
        }

        private static void Expect(string id, string what, OrbitObject target, StatusRefusal r, StatusRefusal expected)
        {
            H.Verdict(RefusalLine(id, what, target, r, expected), r == expected, expected.ToString());
        }

        internal static void B1() { Spawns.With("B1", Targets.NearestNpcOrEnemyShip, Spawns.Npcs, B1On); }

        private static void B1On(OrbitObject t)
        {
            Expect("B1", "Hostile slow 5 s", t,
                   EnemyStatuses.TryApply(t, Ids.HostileSlow, 5f, 1f, (OrbitObject)Targets.OwnShip), StatusRefusal.None);
        }

        internal static void B2()
        {
            OrbitObject t = Targets.OwnShip;
            if (t == null) { H.Log("B2 no target"); return; }
            Expect("B2", "Hostile slow on own ship", t, EnemyStatuses.TryApply(t, Ids.HostileSlow, 5f, 1f, null), StatusRefusal.Stance);
        }

        internal static void B3()
        {
            OrbitObject t = Targets.OwnShip;
            if (t == null) { H.Log("B3 no target"); return; }
            Expect("B3", "Friendly on own ship", t, EnemyStatuses.TryApply(t, Ids.Friendly, 10f, 1f, null), StatusRefusal.None);
        }

        internal static void B4() { Spawns.With("B4", Targets.NearestNpcOrEnemyShip, Spawns.Npcs, B4On); }

        private static void B4On(OrbitObject t)
        {
            Expect("B4", "Friendly on an enemy", t, EnemyStatuses.TryApply(t, Ids.Friendly, 10f, 1f, null), StatusRefusal.Stance);
        }

        internal static void B5() { Spawns.With("B5", Targets.NearestNpcOrEnemyShip, Spawns.Npcs, B5On); }

        private static void B5On(OrbitObject t)
        {
            int accepted = 0;
            StatusRefusal last = StatusRefusal.None;
            for (int i = 0; i < 10; i++)
            {
                last = EnemyStatuses.TryApply(t, Ids.Volley, 8f, 1f, null);
                if (last == StatusRefusal.None) accepted++;
            }
            int stacks = EnemyStatuses.Stacks(t, Ids.Volley);
            H.Verdict("B5 ten TryApply in one frame on " + H.Name(t) + " -> " + accepted + " accepted (last " + last +
                      "), stacks here " + stacks, accepted == 10 && stacks == 10, "10 accepted and 10 stacks");
        }

        internal static void B6() { Spawns.With("B6", Targets.NearestNpcOrEnemyShip, Spawns.Npcs, B6On); }

        private static void B6On(OrbitObject t)
        {
            List<string> done = new List<string>();
            foreach (string key in AllKeys)
            {
                if (!EnemyStatuses.IsActive(t, key)) continue;
                done.Add(Label(key) + " " + EnemyStatuses.TryRemove(t, key));
            }
            H.Log("B6 TryRemove on " + H.Name(t) + " -> " + (done.Count == 0 ? "no harness status live" : H.Join(done)));
        }

        internal static void B7() { Spawns.With("B7", Targets.NearestNpcOrEnemyShip, Spawns.Npcs, B7On); }

        private static void B7On(OrbitObject t)
        {
            StatusRefusal a = EnemyStatuses.TryApply(t, Ids.Volley, 8f, 1f, null);
            H.Log("B7 coalesced apply on " + H.Name(t) + " -> " + a + "; removal in 50 ms");
            Scheduler.After(0.05f, "B7", () =>
            {
                StatusRefusal r = EnemyStatuses.TryRemove(t, Ids.Volley);
                H.Log("B7 TryRemove 50 ms later -> " + r);
                Scheduler.After(1f, "B7", () =>
                    H.Verdict("B7 1 s after the removal: active " + EnemyStatuses.IsActive(t, Ids.Volley),
                              !EnemyStatuses.IsActive(t, Ids.Volley), "the status gone"));
            });
        }

        internal static void B8() { Spawns.With("B8", Targets.NearestNpcWithAbilities, Spawns.Npcs, B8On); }

        private static void B8On(OrbitObject t)
        {
            H.Log("B8 abilities on " + H.Name(t) + ": " + string.Join(", ", EnemyAbilities.Describe(t)));
            Expect("B8", "SuspendsAbilities 5 s", t, EnemyStatuses.TryApply(t, Ids.Suspend, 5f, 1f, null), StatusRefusal.None);
        }

        internal static int B9Team()
        {
            int typed;
            if (!string.IsNullOrEmpty(B9TeamText) && int.TryParse(B9TeamText.Trim(), out typed)) return typed;
            return Targets.MyTeam;
        }

        internal static void B9()
        {
            OrbitObject t = Targets.NearestPlayerShip();
            if (t == null) { H.Log("B9 no target"); return; }
            int team = B9Team();
            string key = Ids.DoorAccess(team);
            StatusRefusal r = EnemyStatuses.TryApply(t, key, 30f, 1f, null, team);
            StatusRefusal expected = PhotonNetwork.IsMasterClient ? StatusRefusal.None : StatusRefusal.NotMaster;
            Expect("B9", "door access (" + key + ") tag " + team + " 30 s", t, r, expected);
        }

        private static void Sabotage(string id, PowerDrain drain)
        {
            StatusPart part = StatusPart.Of<PowerDrain>(drain);
            StatusRefusal r = EnemyStatuses.TryApply(part, Ids.Sabotage, 20f, 0);
            _lastSabotaged = part;
            _hasLastSabotaged = true;
            StatusRefusal expected = PhotonNetwork.IsMasterClient ? StatusRefusal.None : StatusRefusal.NotMaster;
            H.Verdict(id + " sabotage 20 s on " + H.Name(drain) + " part " + part + " -> " + r, r == expected, expected.ToString());
        }

        internal static void B10()
        {
            List<PowerDrain> drains = Targets.NearestDrains(1);
            if (drains.Count == 0) { H.Log("B10 no target"); return; }
            Sabotage("B10", drains[0]);
        }

        internal static void B11()
        {
            List<PowerDrain> drains = Targets.NearestDrains(2);
            if (drains.Count < 2) { H.Log("B11 no target (" + drains.Count + " drain(s) found, 2 needed)"); return; }
            Sabotage("B11", drains[0]);
            Sabotage("B11", drains[1]);
        }

        private static bool SabotagePart(string id, out StatusPart part)
        {
            part = default(StatusPart);
            if (_hasLastSabotaged && EnemyStatuses.IsActive(_lastSabotaged, Ids.Sabotage)) { part = _lastSabotaged; return true; }
            H.Log(id + " no target (press B10 first)");
            return false;
        }

        internal static void B12()
        {
            StatusPart part;
            if (!SabotagePart("B12", out part)) return;
            H.Log("B12 TryRemove on " + part + " -> " + EnemyStatuses.TryRemove(part, Ids.Sabotage) + "; re-apply in 80 ms");
            Scheduler.After(0.08f, "B12", () =>
            {
                H.Log("B12 re-apply 80 ms later -> " + EnemyStatuses.TryApply(part, Ids.Sabotage, 20f, 0));
                Scheduler.After(1f, "B12", () =>
                    H.Verdict("B12 1 s later: active " + EnemyStatuses.IsActive(part, Ids.Sabotage),
                              EnemyStatuses.IsActive(part, Ids.Sabotage), "the status live"));
            });
        }

        internal static void B13()
        {
            StatusPart part;
            if (!SabotagePart("B13", out part)) return;
            _reapplyInRemoval = part;
            _reapplyArmed = true;
            H.Log("B13 armed a re-apply in OnInstanceRemoved; TryRemove on " + part + " -> " +
                  EnemyStatuses.TryRemove(part, Ids.Sabotage));
            Scheduler.After(1f, "B13", () =>
                H.Verdict("B13 1 s later: active " + EnemyStatuses.IsActive(part, Ids.Sabotage) + ", " +
                          H.F(EnemyStatuses.RemainingSeconds(part, Ids.Sabotage)) + " s left",
                          EnemyStatuses.IsActive(part, Ids.Sabotage), "the status live after the re-apply"));
        }

        internal static void B14() { Spawns.With("B14", Targets.NearestNpcOrEnemyShip, Spawns.Npcs, B14On); }

        private static void B14On(OrbitObject t)
        {
            StatusRefusal a = EnemyStatuses.TryApply(t, Ids.Tagged, 8f, 1f, null, 1);
            StatusRefusal b = EnemyStatuses.TryApply(t, Ids.Tagged, 8f, 1f, null, 1);
            StatusRefusal c = EnemyStatuses.TryApply(t, Ids.Tagged, 8f, 1f, null, 2);
            H.Verdict("B14 tags 1, 1, 2 in one frame on " + H.Name(t) + " -> " + a + ", " + b + ", " + c +
                      "; tag here " + EnemyStatuses.Tag(t, Ids.Tagged),
                      a == StatusRefusal.None && b == StatusRefusal.None && c == StatusRefusal.None, "None three times");
        }

        internal static void B15()
        {
            OrbitObject t = Targets.NearestPlayerShip();
            if (t == null) { H.Log("B15 no target"); return; }
            Expect("B15", "TargetForce status 15 s", t, EnemyStatuses.TryApply(t, Ids.TargetForce, 15f, 1f, null), StatusRefusal.None);
        }

        internal static void B16()
        {
            Rows.Clear();
            foreach (string key in AllKeys) EnemyStatuses.GetActive(Rows, key);
            if (Rows.Count == 0) { H.Log("B16 no harness status live"); return; }
            foreach (StatusInstance s in Rows)
                H.Log("B16 " + Label(s.Key) + " " + s.Key + " on " + Describe(s) + " tag " + s.Tag + " stacks " + s.Stacks +
                      " remaining " + H.F(s.RemainingSeconds) + " s (end server time " + s.EndServerTime + ")");
        }

        /// <summary>
        /// A part application of the MasterOnly sabotage status, raised on the framework's
        /// Photon event from this client without the local check. The payload is the
        /// framework's enemy-status message: subtype 2, then op 2 (apply to a part), the part's
        /// view id, the key, the start as a Photon server timestamp, the duration in ms, the
        /// part index and the tag.
        /// </summary>
        internal static void B17()
        {
            List<PowerDrain> drains = Targets.NearestDrains(1);
            if (drains.Count == 0) { H.Log("B17 no target"); return; }
            StatusPart part = StatusPart.Of<PowerDrain>(drains[0]);
            object[] payload =
            {
                (byte)2, (byte)2, part.ViewId, Ids.Sabotage, PhotonNetwork.ServerTimestamp, 20000, part.Index, 0,
            };
            bool sent = PhotonNetwork.RaiseEvent(181, payload,
                new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
            H.Log("B17 forged a MasterOnly part apply of " + Ids.Sabotage + " on " + H.Name(drains[0]) + " part " + part +
                  " from actor " + H.LocalActor + " (master " + PhotonNetwork.IsMasterClient + ") -> sent " + sent);
        }

        internal static void Dump()
        {
            B16();
        }
    }
}
