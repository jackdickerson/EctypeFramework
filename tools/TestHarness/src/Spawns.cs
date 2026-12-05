using System;
using System.Collections.Generic;

using CG;
using CG.Client.Player.Input;
using CG.Game;
using CG.Network;
using CG.Objects;
using CG.Space;
using Photon.Pun;
using ResourceAssets;
using UnityEngine;

namespace EctypeTestHarness
{
    /// <summary>
    /// Targets the harness spawns when a button finds none. The host spawns a stock NPC in
    /// front of the camera through the game's own debug spawner (network-instantiated, so
    /// every client sees it), waits 1 s for it to register in the sector, then runs the
    /// button. A client cannot spawn: the game's scenario spawns are host-only and so is this.
    /// Every spawn is remembered so <see cref="Clear"/> can remove it.
    /// </summary>
    internal static class Spawns
    {
        /// <summary>Stock NPCs tried in order, by asset name. Each is a single craft that carries
        /// an ability the framework can suspend (a sniper's lock-on cycle, a summoner's call), so
        /// one spawn serves every button. A drone cannot be spawned alone: it reads its parent
        /// swarm from the instantiation data and throws without one. A swarm spawns its drones
        /// as separate objects that Clear would not reach.</summary>
        internal static readonly string[] Npcs =
            { "Specialist_HOLLOW_Sniper", "Specialist_HOLLOW_Summoner_Shield", "Specialist_HOLLOW_Bomber_Shield" };

        /// <summary>Metres ahead of the camera, beyond the spawner's own bounds offset, so the
        /// NPC appears outside the hull.</summary>
        private const int AheadMetres = 200;

        private static readonly List<AbstractCloneStarObject> Spawned = new List<AbstractCloneStarObject>();

        internal static int Count
        {
            get
            {
                Spawned.RemoveAll(o => o == null);
                return Spawned.Count;
            }
        }

        /// <summary>
        /// Runs <paramref name="run"/> on what <paramref name="find"/> returns. When it returns
        /// nothing, the host spawns the first of <paramref name="assets"/> that resolves and
        /// tries once more 1 s later.
        /// </summary>
        internal static void With<T>(string id, Func<T> find, string[] assets, Action<T> run) where T : class
        {
            T t = find();
            if (t != null) { run(t); return; }
            AbstractCloneStarObject made = Spawn(id, assets);
            if (made == null) return;
            Scheduler.After(1f, id, () =>
            {
                T again = find();
                if (again == null) { H.Log(id + " spawned " + H.Name(made) + " but still found no target"); return; }
                run(again);
            });
        }

        private static AbstractCloneStarObject Spawn(string id, string[] assets)
        {
            if (!PhotonNetwork.IsMasterClient)
            {
                H.Log(id + " no target; only the host can spawn one");
                return null;
            }
            if (GameSessionManager.ActiveSector == null || Targets.Me == null || Camera.main == null)
            {
                H.Log(id + " no target, and nothing can be spawned outside a mission");
                return null;
            }
            CloneStarObjectContainer container = CloneStarObjectContainer.Instance;
            if (container == null) { H.Log(id + " no target; the spawnable-object catalogue is not loaded"); return null; }
            foreach (string name in assets)
            {
                CloneStarObjectDef def = ByName(container, name);
                if (def == null) continue;
                HashSet<SpaceCraft> before = new HashSet<SpaceCraft>(UnityEngine.Object.FindObjectsOfType<SpaceCraft>());
                AbstractCloneStarObject made;
                try { made = DebugInput.SpawnByGUID(def.AssetGuid, AheadMetres); }
                catch (Exception e)
                {
                    // The network instantiate can leave the object in the scene before the
                    // game's own setup throws; record it so S3 still reaches it.
                    int left = 0;
                    foreach (SpaceCraft c in UnityEngine.Object.FindObjectsOfType<SpaceCraft>())
                        if (c != null && !before.Contains(c)) { Spawned.Add(c); left++; }
                    H.Log(id + " spawning " + name + " threw in the game's setup (" + e.GetType().Name + ": " + e.Message +
                          "); " + left + " object(s) it left behind recorded for S3");
                    continue;
                }
                if (made == null) { H.Log(id + " spawning " + name + " returned nothing"); continue; }
                Spawned.Add(made);
                H.Log(id + " no target; spawned " + H.Name(made) + ", running in 1 s");
                return made;
            }
            H.Log(id + " no target, and none of " + string.Join(", ", assets) + " is in the spawnable-object catalogue");
            return null;
        }

        /// <summary>By the asset's file name. The container's own name lookup loads every
        /// asset in the catalogue to read its name; the path needs no load.</summary>
        private static CloneStarObjectDef ByName(CloneStarObjectContainer container, string name)
        {
            foreach (CloneStarObjectDef d in container.AssetDescriptions)
            {
                string path = d == null ? null : d.Path;
                if (string.IsNullOrEmpty(path)) continue;
                if (string.Equals(System.IO.Path.GetFileNameWithoutExtension(path), name, StringComparison.OrdinalIgnoreCase))
                    return d;
            }
            return null;
        }

        /// <summary>Removes every object the harness spawned that still exists. A space craft
        /// is killed the way the game's own destroy_enemy console command does it; anything
        /// else is network-destroyed.</summary>
        internal static void Clear()
        {
            if (!PhotonNetwork.IsMasterClient) { H.Log("S3 only the host spawned anything, so only the host clears"); return; }
            int cleared = 0;
            foreach (AbstractCloneStarObject o in Spawned)
            {
                if (o == null || o.DestroyRequested) continue;
                try
                {
                    SpaceCraft craft = o as SpaceCraft;
                    if (craft != null)
                    {
                        if (craft.IsBeingDestroyed) continue;
                        craft.ApplyRawDamage(craft.HitPoints, craft);
                    }
                    else ObjectFactory.DestroyCloneStarObject(o);
                    cleared++;
                }
                catch (Exception e) { H.Log("S3 clearing " + H.Name(o) + " threw: " + e.Message); }
            }
            Spawned.Clear();
            H.Log("S3 cleared " + cleared + " harness-spawned object(s)");
        }
    }
}
