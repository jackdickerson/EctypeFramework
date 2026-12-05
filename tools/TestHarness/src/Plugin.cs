using System;
using System.Collections.Generic;

using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using Ectype;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EctypeTestHarness
{
    /// <summary>
    /// The in-game test harness for the Ectype Framework: start-up registrations for every
    /// row of tools/TestHarness/TEST-SCRIPT.md, and a window (F9) with one button per action.
    /// A test tool. Never ship it to players.
    /// </summary>
    [BepInPlugin(PLUGIN_GUID, "Ectype Test Harness", PLUGIN_VERSION)]
    [BepInProcess("Void Crew.exe")]
    [BepInDependency("jack.voidcrew.ectype")]
    public class Plugin : BaseUnityPlugin
    {
        public const string PLUGIN_GUID = "jack.voidcrew.ectype.testharness";
        // Keep equal to <Version> in the csproj.
        public const string PLUGIN_VERSION = "0.31.1";

        internal static ConfigEntry<Key> ToggleKey;
        internal static string FrameworkVersion = "?";
        private static readonly HashSet<string> _skips = new HashSet<string>();

        internal static bool Skips(string part) { return _skips.Contains(part); }

        private void Awake()
        {
            H.Source = Logger;
            try
            {
                PluginInfo fw;
                if (Chainloader.PluginInfos.TryGetValue("jack.voidcrew.ectype", out fw))
                    FrameworkVersion = fw.Metadata.Version.ToString();
            }
            catch { }

            ToggleKey = Config.Bind("General", "ToggleKey", Key.F9, "Opens and closes the harness window.");
            ConfigEntry<string> skip = Config.Bind("Debug", "SkipStartup", "",
                "Comma-separated start-up parts to leave out, for isolating a fault: statuses, values, " +
                "contributions, mutators, stats, content, rpc, patches, logwatch, window. Empty runs them all.");
            foreach (string s in skip.Value.Split(','))
                if (s.Trim().Length > 0) _skips.Add(s.Trim().ToLowerInvariant());
            if (_skips.Count > 0) H.Log("start-up skips: " + string.Join(", ", new List<string>(_skips).ToArray()));
            if (!Skips("logwatch")) FrameworkLogWatch.Install();

            H.Safe("start-up registrations", () => Registrations.RegisterAll(Config));
            if (!Skips("rpc")) H.Safe("RpcContext.Enable", RpcContext.Enable);
            Harmony harmony = new Harmony(PLUGIN_GUID);
            foreach (Type patch in new[] { typeof(PowerDrainRequestProbe), typeof(FabricatorShopPatch) })
            {
                if (Skips("patches")) break;
                Type p = patch;
                H.Safe("patch " + p.Name, () => harmony.CreateClassProcessor(p).Patch());
            }

            if (Skips("window")) return;
            GameObject driver = new GameObject("EctypeTestHarness.Window");
            DontDestroyOnLoad(driver);
            driver.hideFlags = HideFlags.HideAndDontSave;
            driver.AddComponent<HarnessWindow>();
        }
    }
}
