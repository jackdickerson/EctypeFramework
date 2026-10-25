using System.Collections.Generic;

using CG.Game;
using CG.Game.Player;
using Ectype;
using Photon.Pun;

namespace EctypeTestHarness
{
    /// <summary>Tab C: character statuses and requests.</summary>
    internal static class Characters
    {
        internal const float PunchReach = 2.6f, PunchInterval = 0.45f, PunchDamage = 10f;

        private static string Actor(Player p)
        {
            try { return p != null && p.PhotonPlayer != null ? p.PhotonPlayer.ActorNumber.ToString() : "none"; }
            catch { return "?"; }
        }

        private static CharacterStatusDef Logged(CharacterStatusDef def, string label)
        {
            def.OnApplied = (p, stacks) => H.Safe(label + " OnApplied", () =>
                H.Log(label + " " + def.DisplayName + " on " + H.Name(p) + " (stacks " + stacks + ")"));
            def.OnRemoved = p => H.Safe(label + " OnRemoved", () => H.Log(label + " " + def.DisplayName + " off " + H.Name(p)));
            if (def.AcceptsRequests)
                def.OnRequestApplied = (target, requester, magnitude, stacks) => H.Safe(label + " OnRequestApplied", () =>
                    H.Log(label + " OnRequestApplied requester " + Actor(requester) + " magnitude " + H.F(magnitude) +
                          " stacks " + stacks + " distance " + H.F(Targets.DistanceTo(requester)) + " m"));
            CharacterStatuses.Register(def);
            Registrations.AddStatus(def.Key, label);
            return def;
        }

        internal static void RegisterTemplates()
        {
            Logged(new CharacterStatusDef(Ids.Guard) { DisplayName = "Guard" }
                .AddAllVulnerabilities("percent", -0.5f), "C1");

            Logged(new CharacterStatusDef(Ids.Slow)
            {
                DisplayName = "Harness Slow",
                AcceptsRequests = true,
                Stance = StatusStance.Friendly,
                MaxRange = 5f, RequiresLineOfSight = true, RefuseInTube = true,
                MinInterval = 2f, Burst = 1,
                MaxSeconds = 4f, MaxMagnitude = 1f,
                Presented = true,
            }.AddStat("MotorAcceleration", "percent", -0.5f), "C2");

            Logged(new CharacterStatusDef(Ids.SlowSeated)
            {
                DisplayName = "Harness Slow (refuses seated)",
                AcceptsRequests = true,
                Stance = StatusStance.Friendly,
                MaxRange = 5f, RequiresLineOfSight = true, RefuseInTube = true, RefuseSeated = true,
                MinInterval = 2f, Burst = 1,
                MaxSeconds = 4f, MaxMagnitude = 1f,
                Presented = true,
            }.AddStat("MotorAcceleration", "percent", -0.5f), "C5");

            Logged(new CharacterStatusDef(Ids.Punch)
            {
                DisplayName = "Harness Punch",
                AcceptsRequests = true,
                Stance = StatusStance.Hostile,
                MinSeconds = 0.25f, MaxSeconds = 0.25f,
                MaxRange = PunchReach, MinInterval = PunchInterval, Burst = 2, MaxMagnitude = PunchDamage,
                MaxRangeFor = p => PunchReach * ModStats.Get(p.Stats, FrameworkStats.MeleeReach),
                MinIntervalFor = p => PunchInterval * ModStats.Get(p.Stats, FrameworkStats.MeleeCooldown),
            }, "C6");

            Logged(new CharacterStatusDef(Ids.ReachBuff) { DisplayName = "Harness Reach" }
                .AddStat(FrameworkStats.MeleeReach, "percent", 0.2f), "C7");

            Logged(new CharacterStatusDef(Ids.MasterOnly)
            {
                DisplayName = "Harness MasterOnly",
                AcceptsRequests = true,
                Stance = StatusStance.MasterOnly,
            }.AddStat("MotorAcceleration", "percent", -0.1f), "C8");
        }

        // ---- buttons ----------------------------------------------------------------------

        internal static void C1()
        {
            Player me = Targets.Me;
            if (me == null) { H.Log("C1 no target"); return; }
            CharacterStatuses.Apply(me, Ids.Guard, 10f);
            H.Verdict("C1 Guard on self 10 s -> active " + CharacterStatuses.IsActive(me, Ids.Guard),
                      CharacterStatuses.IsActive(me, Ids.Guard), "active");
        }

        private static void Request(string id, string key, float seconds, float magnitude)
        {
            Player t = Targets.NearestCrewmate();
            if (t == null) { H.Log(id + " no target"); return; }
            float d = Targets.DistanceTo(t);
            CharacterStatusRequest r = CharacterStatuses.Request(t, key, seconds, magnitude);
            H.Log(id + " requested " + key + " on " + H.Name(t) + " (actor " + Actor(t) + ", " + H.F(d) + " m, " +
                  H.F(seconds) + " s, magnitude " + H.F(magnitude) + ") -> " + (r.Done ? "refused here: " + r.Refusal : "sent " + r.Sent));
            if (!r.Done)
                r.OnCompleted(x => H.Safe(id + " answer", () => H.Log(id + " answered " + x.Refusal + " by actor " + Actor(t))));
        }

        internal static void C2() { Request("C2", Ids.Slow, 3f, 1f); }

        internal static void C3()
        {
            C2();
            Scheduler.After(0.5f, "C3", () => Request("C3", Ids.Slow, 3f, 1f));
        }

        internal static void C4()
        {
            for (int i = 0; i < 10; i++)
            {
                int n = i + 1;
                Scheduler.After(2.1f * i, "C4", () => Request("C4 #" + n, Ids.Slow, 3f, 1f));
            }
        }

        internal static void C5() { Request("C5", Ids.SlowSeated, 3f, 1f); }

        internal static void C6()
        {
            float damage = PunchDamage * ModStats.Get(StatCollectionKind.Character, FrameworkStats.MeleeDamage);
            Request("C6", Ids.Punch, 0.25f, damage);
        }

        internal static void C7()
        {
            Player me = Targets.Me;
            if (me == null) { H.Log("C7 no target"); return; }
            CharacterStatuses.Apply(me, Ids.ReachBuff, 30f);
            H.Log("C7 MeleeReach x1.2 as a character status on self 30 s -> active " +
                  CharacterStatuses.IsActive(me, Ids.ReachBuff) + ", MeleeReach here " +
                  H.F(ModStats.Get(StatCollectionKind.Character, FrameworkStats.MeleeReach)));
        }

        /// <summary>The MasterOnly status requested on every other player's character, or on this
        /// player's own when alone. A client that is not the master is refused Stance before
        /// anything is sent; the master is judged by its actor, dead or alive.</summary>
        internal static void C8()
        {
            Player me = Targets.Me;
            List<Player> targets = new List<Player>();
            if (ClientGame.Current != null)
                foreach (Player p in ClientGame.Current.Players)
                    if (p != null && p != me) targets.Add(p);
            if (targets.Count == 0 && me != null) targets.Add(me);
            if (targets.Count == 0) { H.Log("C8 no target"); return; }
            bool master = PhotonNetwork.IsMasterClient;
            foreach (Player t in targets)
            {
                Player target = t;
                CharacterStatusRequest r = CharacterStatuses.Request(target, Ids.MasterOnly, 5f, 1f);
                string line = "C8 MasterOnly request on " + H.Name(target) + " (actor " + Actor(target) + ", this player " +
                              (me == null ? "has no character" : me.IsDead ? "dead" : "alive") + ") -> ";
                if (!master)
                    H.Verdict(line + (r.Done ? r.Refusal.ToString() : "sent"),
                              r.Done && r.Refusal == CharacterStatusRefusal.Stance, "Stance on a client that is not the master");
                else if (r.Done)
                    H.Log(line + r.Refusal);
                else
                    r.OnCompleted(x => H.Safe("C8 answer", () =>
                        H.Verdict(line + "answered " + x.Refusal, x.Refusal == CharacterStatusRefusal.None, "None from the master")));
            }
        }
    }
}
