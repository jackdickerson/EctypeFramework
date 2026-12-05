using System;
using System.Linq;
using System.Reflection;

using CG.Objects;
using CG.Ship.Object;
using Ectype;
using HarmonyLib;
using ResourceAssets;
using UnityEngine;

namespace EctypeTestHarness
{
    /// <summary>Tab G: two published carryables cloned from the stock heatsink, the fabricator
    /// entries that make them printable, and the ModContent dump.</summary>
    internal static class Content
    {
        /// <summary>Stock weapon mod "Heatsink MkI", the donor of both copies.</summary>
        private const string DonorGuid = "67819aed3fd8de240a7e3f610f1d3267";

        private static bool _queued, _done;
        private static float _next;

        internal static void Queue() { _queued = true; }

        /// <summary>Once a second until done: publish once the donor resolves, and register
        /// F8's vanilla-GUID mutator once the mutator container holds a vanilla mutator.</summary>
        internal static void Tick()
        {
            if (!_queued || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1f;
            H.Safe("F8 vanilla-GUID mutator", () => Registrations.TryRegisterVanillaCopy());
            if (_done) return;
            CarryableDef donor;
            if (!TryGetDonor(out donor)) return;
            _done = true;
            H.Safe("G1 publish", () => Registrations.Heatsink = Publish(donor, Ids.HeatsinkGuid, "HarnessHeatsink",
                "Harness Heatsink", "Test harness: a copy of the stock heatsink, listed.", false,
                PurchasableItemSubCategory.Mods_Offensive));
            H.Safe("G2 publish", () => Registrations.Terminal = Publish(donor, Ids.TerminalGuid, "HarnessTerminal",
                "Harness Terminal", "Test harness: a component, printable at the fabricator, listed nowhere.", true,
                PurchasableItemSubCategory.Resources_Support));
        }

        private static ContentHandle Publish(CarryableDef donor, string guid, string objectName, string displayName,
                                             string description, bool component, PurchasableItemSubCategory category)
        {
            GameObject prefab = CopyPrefab(donor.Asset.gameObject, objectName);
            ContentHandle h = RuntimeContent.Publish(ContentKind.Carryable, new GUIDUnion(guid),
                new ContentAssets
                {
                    Asset = prefab,
                    Description = description,
                    Icon = donor.ContextInfo != null ? donor.ContextInfo.Icon : null,
                    Crafting = new CraftingRules
                    {
                        CraftingMethod = CraftMethod.Resource,
                        Creation = new ResourceCurrency(ResourceType.Alloys, 30),
                        CanBeRecycled = true,
                        Recycle = new ResourceCurrency(ResourceType.Alloys, 10),
                    },
                    ItemCategory = category,
                    Rarity = RarityType.Common,
                },
                new ModContentEntry
                {
                    DisplayName = displayName,
                    Owner = Ids.Guid,
                    Tier = 1,
                    IsComponent = component,
                });
            H.Log((component ? "G2 " : "G1 ") + displayName + " " + guid + " published -> " + h.State +
                  (h.Reason != null ? " (" + h.Reason + ")" : ""));
            return h;
        }

        private static bool TryGetDonor(out CarryableDef donor)
        {
            donor = null;
            try
            {
                CarryableContainer c = CarryableContainer.Instance;
                return c != null && c.TryGetByGuid(new GUIDUnion(DonorGuid), out donor) && donor != null && donor.Asset != null;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>A dormant copy of a prefab, kept across scene loads, as the game's own
        /// converter keeps a runtime prefab.</summary>
        private static GameObject CopyPrefab(GameObject donor, string name)
        {
            GameObject holder = new GameObject("EctypeTestHarness.Holder");
            holder.SetActive(false);
            GameObject copy = UnityEngine.Object.Instantiate(donor, holder.transform, false);
            copy.name = name;
            copy.SetActive(false);
            copy.transform.SetParent(null, false);
            UnityEngine.Object.DontDestroyOnLoad(copy);
            UnityEngine.Object.Destroy(holder);
            return copy;
        }

        internal static void G3()
        {
            int n = 0;
            foreach (ModContentEntry e in ModContent.All)
            {
                n++;
                H.Log("G3 " + e.Guid.AsHex() + " " + e.Kind + " '" + e.DisplayName + "' owner " + e.Owner +
                      " category " + e.Category + " tier " + e.Tier + (e.IsComponent ? " IsComponent" : " listed") +
                      " pvp " + e.PvpLegal + " available " + ModContent.IsAvailable(e.Guid));
            }
            H.Log("G3 ModContent: " + n + " entr(ies), api v" + ModContent.ApiVersion);
        }

        /// <summary>G4: alloys for the print rows, through the game's own path: the supplies
        /// manager's owner (the master client) sends the new total to every client.</summary>
        internal static void G4()
        {
            GameSessionSuppliesManager m = GameSessionSuppliesManager.Instance;
            if (m == null) { H.Log("G4 no supplies manager here; start a mission first"); return; }
            if (m.photonView == null || !m.photonView.IsMine)
            {
                H.Log("G4 this client does not own the supplies manager; press G4 on the host");
                return;
            }
            int before = m.AlloyAmount;
            m.ModifyAlloyCount(GrantAlloys, ResourceChangeAlloy.DEBUG, GUIDUnion.Empty());
            H.Log("G4 alloys " + before + " -> " + (before + GrantAlloys) + " sent");
        }

        private const int GrantAlloys = 200;

        internal static void Dump()
        {
            H.Log("S1 content: heatsink " + (Registrations.Heatsink != null ? Registrations.Heatsink.State.ToString() : "not published") +
                  ", terminal " + (Registrations.Terminal != null ? Registrations.Terminal.State.ToString() : "not published") +
                  ", RuntimeContent " + RuntimeContent.Status);
        }
    }

    /// <summary>G1 and G2: every fabricator shop gets both entries as it is built, on every
    /// client, through the shop's own TryAddItem.</summary>
    [HarmonyPatch]
    internal static class FabricatorShopPatch
    {
        private static MethodBase TargetMethod()
        {
            return AccessTools.GetDeclaredConstructors(typeof(FabricatorData)).FirstOrDefault();
        }

        private static void Postfix(FabricatorData __instance)
        {
            H.Safe("G2 fabricator postfix", () =>
            {
                if (__instance == null || __instance.CraftingData == null) return;
                __instance.CraftingData.TryAddItem(new GUIDUnion(Ids.HeatsinkGuid));
                __instance.CraftingData.TryAddItem(new GUIDUnion(Ids.TerminalGuid));
            });
        }
    }
}
