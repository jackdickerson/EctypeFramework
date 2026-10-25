using System;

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
        public const string PLUGIN_VERSION = "0.31.0";

        internal static ConfigEntry<Key> ToggleKey;
        internal static string FrameworkVersion = "?";

        private void Awake()
        {
            H.Source = Logger;
            FrameworkLogWatch.Install();
            try
            {
                PluginInfo fw;
                if (Chainloader.PluginInfos.TryGetValue("jack.voidcrew.ectype", out fw))
                    FrameworkVersion = fw.Metadata.Version.ToString();
            }
            catch { }

            ToggleKey = Config.Bind("General", "ToggleKey", Key.F9, "Opens and closes the harness window.");

            H.Safe("start-up registrations", () => Registrations.RegisterAll(Config));
            H.Safe("RpcContext.Enable", RpcContext.Enable);
            Harmony harmony = new Harmony(PLUGIN_GUID);
            foreach (Type patch in new[] { typeof(PowerDrainRequestProbe), typeof(FabricatorShopPatch) })
            {
                Type p = patch;
                H.Safe("patch " + p.Name, () => harmony.CreateClassProcessor(p).Patch());
            }

            GameObject driver = new GameObject("EctypeTestHarness.Window");
            DontDestroyOnLoad(driver);
            driver.hideFlags = HideFlags.HideAndDontSave;
            driver.AddComponent<HarnessWindow>();
        }
    }
}
