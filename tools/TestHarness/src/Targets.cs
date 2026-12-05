using System.Collections.Generic;

using CG.Client.Player.Interactions;
using CG.Game;
using CG.Game.Player;
using CG.Space;
using Ectype;
using Gameplay.Power;
using Photon.Pun;
using UnityEngine;

namespace EctypeTestHarness
{
    /// <summary>
    /// The finders the catalogue names. Each runs at press time and returns null when nothing
    /// qualifies; the caller logs "no target".
    /// </summary>
    internal static class Targets
    {
        internal const float NpcRange = 1000f;
        internal const float CrewmateRange = 10f;
        internal const float LookRange = 3f;

        /// <summary>The interaction raycast's layers, as the game's own raycast handler casts them.</summary>
        private static readonly string[] LookLayers = { "StaticPlatform", "InteractiveObjects", "MovingPlatform" };

        internal static Player Me
        {
            get { return LocalPlayer.Instance; }
        }

        /// <summary>Where distances are measured from: the camera, else the local character.</summary>
        internal static Vector3 Origin
        {
            get
            {
                Camera cam = Camera.main;
                if (cam != null) return cam.transform.position;
                Player me = Me;
                return me != null ? me.transform.position : Vector3.zero;
            }
        }

        /// <summary>This player's crew ship, through Topology; the game's getter only when
        /// Topology names none (outside a mission it is null too).</summary>
        internal static PlayerControlledShip OwnShip
        {
            get
            {
                PlayerControlledShip s = null;
                try { s = Topology.CrewShipOf(PhotonNetwork.LocalPlayer); } catch { }
                if (s == null && ClientGame.Current != null) s = ClientGame.Current.PlayerShip;
                return s;
            }
        }

        /// <summary>This player's team: the faction under a team match, 1 otherwise.</summary>
        internal static int MyTeam
        {
            get
            {
                try { return Topology.TeamMatch ? Topology.ForceOf(PhotonNetwork.LocalPlayer) : 1; }
                catch { return 1; }
            }
        }

        /// <summary>The nearest hostile NPC ship or turret within 1 km: a space craft that is
        /// not a player ship, on another side from this player.</summary>
        internal static OrbitObject NearestNpc()
        {
            object me = (object)Me ?? PhotonNetwork.LocalPlayer;
            Vector3 o = Origin;
            OrbitObject best = null;
            float bestD = NpcRange;
            foreach (SpaceCraft c in Object.FindObjectsOfType<SpaceCraft>())
            {
                if (c == null || c is PlayerControlledShip || c.IsDestroyed) continue;
                if (me == null || !Topology.Hostile(me, c)) continue;
                float d = Vector3.Distance(o, c.transform.position);
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }

        /// <summary>The nearest hostile NPC within 1 km that has an ability to suspend. Swarm
        /// fighters and plain drones have none, so suspending them proves nothing.</summary>
        internal static OrbitObject NearestNpcWithAbilities()
        {
            object me = (object)Me ?? PhotonNetwork.LocalPlayer;
            Vector3 o = Origin;
            OrbitObject best = null;
            float bestD = NpcRange;
            foreach (SpaceCraft c in Object.FindObjectsOfType<SpaceCraft>())
            {
                if (c == null || c is PlayerControlledShip || c.IsDestroyed) continue;
                if (me == null || !Topology.Hostile(me, c)) continue;
                float d = Vector3.Distance(o, c.transform.position);
                if (d < bestD && EnemyAbilities.HasAny(c)) { bestD = d; best = c; }
            }
            return best;
        }

        /// <summary>The nearest player ship on another side from this player, any distance.</summary>
        internal static PlayerControlledShip NearestEnemyPlayerShip()
        {
            object me = (object)Me ?? PhotonNetwork.LocalPlayer;
            PlayerControlledShip best = null;
            float bestD = float.MaxValue;
            Vector3 o = Origin;
            foreach (PlayerControlledShip s in Topology.Ships)
            {
                if (s == null || me == null || !Topology.Hostile(me, s)) continue;
                float d = Vector3.Distance(o, s.transform.position);
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        /// <summary>The nearest NPC, else the nearest enemy player ship (B1's fallback).</summary>
        internal static OrbitObject NearestNpcOrEnemyShip()
        {
            OrbitObject t = NearestNpc();
            return t != null ? t : NearestEnemyPlayerShip();
        }

        /// <summary>The nearest player ship other than this player's own, falling back to its
        /// own in co-op.</summary>
        internal static PlayerControlledShip NearestPlayerShip()
        {
            PlayerControlledShip own = OwnShip;
            PlayerControlledShip best = null;
            float bestD = float.MaxValue;
            Vector3 o = Origin;
            foreach (PlayerControlledShip s in Topology.Ships)
            {
                if (s == null || s == own) continue;
                float d = Vector3.Distance(o, s.transform.position);
                if (d < bestD) { bestD = d; best = s; }
            }
            return best != null ? best : own;
        }

        /// <summary>The nearest other player character within 10 m.</summary>
        internal static Player NearestCrewmate()
        {
            Player me = Me;
            if (me == null || ClientGame.Current == null) return null;
            Player best = null;
            float bestD = CrewmateRange;
            foreach (Player p in ClientGame.Current.Players)
            {
                if (p == null || p == me) continue;
                float d = Vector3.Distance(me.transform.position, p.transform.position);
                if (d <= bestD) { bestD = d; best = p; }
            }
            return best;
        }

        internal static float DistanceTo(Player p)
        {
            Player me = Me;
            return me != null && p != null ? Vector3.Distance(me.transform.position, p.transform.position) : -1f;
        }

        /// <summary>The nearest power drains to the camera, nearest first.</summary>
        internal static List<PowerDrain> NearestDrains(int count)
        {
            Vector3 o = Origin;
            List<PowerDrain> all = new List<PowerDrain>(Object.FindObjectsOfType<PowerDrain>());
            all.RemoveAll(d => d == null);
            all.Sort((a, b) => Vector3.Distance(o, a.transform.position).CompareTo(Vector3.Distance(o, b.transform.position)));
            if (all.Count > count) all.RemoveRange(count, all.Count - count);
            return all;
        }

        /// <summary>A ray from the camera to the first interactable within 3 m. A solid
        /// collider in front of it hides it, as the game's own pick does.</summary>
        internal static AbstractInteractable LookedAt()
        {
            Camera cam = Camera.main;
            if (cam == null) return null;
            RaycastHit[] hits = Physics.RaycastAll(cam.transform.position, cam.transform.forward, LookRange,
                                                   LayerMask.GetMask(LookLayers), QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                AbstractInteractable i;
                if (AbstractInteractable.GetByCollider(hit.collider, out i) && i != null) return i;
                if (!hit.collider.isTrigger) return null;
            }
            return null;
        }
    }
}
