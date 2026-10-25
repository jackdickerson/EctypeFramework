using System;
using System.Collections.Generic;

using CG.Space;
using Ectype;
using Photon.Pun;
using UnityEngine;

namespace EctypeTestHarness
{
    /// <summary>Tabs S and H: the title line, the dump, marks and the topology readout.</summary>
    internal static class State
    {
        private static int _marks;
        internal static string RowId = "";

        internal static string Contract
        {
            get
            {
                try
                {
                    object v;
                    if (PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue("Ectype", out v) && v != null)
                        return v.ToString();
                }
                catch { }
                int c = FrameworkLogWatch.Instance.Contract;
                return c > 0 ? c.ToString() : "?";
            }
        }

        /// <summary>Framework version, network contract, actor, master, ship count and
        /// provider, this player's ship number and team.</summary>
        internal static string Title
        {
            get
            {
                string ships = "?", provider = "?", mine = "?";
                try
                {
                    ships = Topology.Ships.Count.ToString();
                    provider = Topology.Provider;
                    PlayerControlledShip own = Topology.CrewShipOf(PhotonNetwork.LocalPlayer);
                    mine = own != null ? Topology.ShipNumberOf(own).ToString() : "none";
                }
                catch { }
                return "Ectype " + Plugin.FrameworkVersion + " | contract " + Contract + " | actor " + H.LocalActor +
                       (PhotonNetwork.IsMasterClient ? " | master" : PhotonNetwork.InRoom ? " | client" : " | no room") +
                       " | ships " + ships + " (" + provider + ") | my ship " + mine + " team " + Targets.MyTeam;
            }
        }

        internal static void S1()
        {
            H.Log("S1 " + Title);
            H.Log("S1 harness " + Plugin.PLUGIN_VERSION + ", room " + (PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom.Name : "none") +
                  ", players " + (PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom.PlayerCount : 0) +
                  ", session " + SessionData.SessionId + ", registrations " + (Registrations.Summary(false) ?? "still settling"));
            Registrations.Dump();
            Section("S1 statuses", Statuses.Dump);
            Section("S1 gates", Gates.Dump);
            Section("S1 values", Values.Dump);
            Section("S1 stats", Stats.Dump);
            Section("S1 content", Content.Dump);
            Section("S1 topology", H1);
        }

        private static void Section(string id, Action a) { H.Safe(id, a); }

        internal static void S2()
        {
            _marks++;
            string row = string.IsNullOrEmpty(RowId) ? "" : " " + RowId.Trim();
            H.Log("===== MARK " + _marks + row + " =====");
        }

        internal static void H1()
        {
            H.Log("H1 ships " + Topology.Ships.Count + " provider " + Topology.Provider + ", team match " + Topology.TeamMatch +
                  ", multi " + Topology.Multi);
            foreach (PlayerControlledShip s in Topology.Ships)
                if (s != null)
                    H.Log("H1 ship " + Topology.ShipNumberOf(s) + " " + H.Name(s) + " force " + Topology.ForceOf(s));
            if (!PhotonNetwork.InRoom) { H.Log("H1 no room: no players"); return; }
            foreach (Photon.Realtime.Player p in PhotonNetwork.PlayerList)
            {
                PlayerControlledShip crew = Topology.CrewShipOf(p);
                PlayerControlledShip aboard = Topology.AboardShipOf(p);
                H.Log("H1 actor " + p.ActorNumber + (p.IsMasterClient ? " (master)" : "") + (p.IsLocal ? " (me)" : "") +
                      " crew ship " + (crew != null ? Topology.ShipNumberOf(crew).ToString() : "none") +
                      " aboard ship " + (aboard != null ? Topology.ShipNumberOf(aboard).ToString() : "none") +
                      " team " + Topology.ForceOf(p) + " team match " + Topology.TeamMatch +
                      " living ships " + Topology.Ships.Count + " provider " + Topology.Provider);
            }
        }
    }

    /// <summary>Runs a delayed step on the main thread, wrapped like every button.</summary>
    internal static class Scheduler
    {
        private struct Item { internal float At; internal string Id; internal Action Run; }
        private static readonly List<Item> Items = new List<Item>();

        internal static void After(float seconds, string id, Action run)
        {
            Items.Add(new Item { At = Time.unscaledTime + seconds, Id = id, Run = run });
        }

        internal static void Update()
        {
            if (Items.Count == 0) return;
            float now = Time.unscaledTime;
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].At > now) continue;
                Item it = Items[i];
                Items.RemoveAt(i--);
                H.Safe(it.Id, it.Run);
            }
        }
    }
}
