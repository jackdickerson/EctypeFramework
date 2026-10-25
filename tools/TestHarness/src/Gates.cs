using System;
using System.Collections.Generic;

using CG.Client.Player.Interactions;
using Ectype;
using Gameplay.Power;
using HarmonyLib;
using Photon.Pun;

namespace EctypeTestHarness
{
    /// <summary>Tab D: interaction gate toggles, the classifier and the RPC context probe.</summary>
    internal static class Gates
    {
        internal sealed class Toggle
        {
            internal string Id, Label, GateId;
            internal Func<GateQuery, bool> Refuse;
            internal bool On;
        }

        internal static readonly List<Toggle> Toggles = new List<Toggle>
        {
            New("D1", "Host-only helm", "host-only-helm", q => q.Kind == InteractionKind.Helm && !q.ActorIsHost),
            New("D2", "Refuse helm for host", "refuse-helm-host", q => q.Kind == InteractionKind.Helm && q.ActorIsHost),
            New("D3", "Refuse pick-up for non-host", "refuse-pickup", q => q.Kind == InteractionKind.CarryablePickup && !q.ActorIsHost),
            New("D4", "Refuse socket release for non-host", "refuse-socket-release", q => q.Kind == InteractionKind.SocketRelease && !q.ActorIsHost),
            New("D5", "Refuse ShipPowerSwitch", "refuse-ship-power", q => q.Kind == InteractionKind.ShipPowerSwitch),
            New("D6", "Refuse ModulePowerSwitch", "refuse-module-power", q => q.Kind == InteractionKind.ModulePowerSwitch),
            New("D7", "Refuse any power switch", "refuse-any-power", q => q.Kind.IsPowerSwitch()),
            New("D8", "Refuse AirlockSafety", "refuse-airlock-safety", q => q.Kind == InteractionKind.AirlockSafety),
            New("D9", "Refuse AirlockPressurize", "refuse-airlock-pressurize", q => q.Kind == InteractionKind.AirlockPressurize),
            New("D10", "Refuse Minigame", "refuse-minigame", q => q.Kind == InteractionKind.Minigame),
        };

        internal static bool RpcProbeOn;   // D12

        private static Toggle New(string id, string label, string name, Func<GateQuery, bool> refuse)
        {
            return new Toggle { Id = id, Label = label, GateId = Ids.Of(name), Refuse = refuse };
        }

        internal static void Flip(Toggle t)
        {
            if (!t.On)
            {
                Toggle captured = t;
                bool ok = InteractionGate.Register(t.GateId, q =>
                    captured.Refuse(q) ? Refusal.Because(captured.Id + " " + captured.Label, "HARNESS " + captured.Id + ": " + captured.Label.ToUpperInvariant() + ".")
                                       : Refusal.Allowed);
                t.On = ok;
                H.Verdict(t.Id + " " + t.Label + " on: Register(" + t.GateId + ") -> " + ok, ok, "true");
            }
            else
            {
                bool ok = InteractionGate.Unregister(t.GateId);
                t.On = false;
                H.Log(t.Id + " " + t.Label + " off: Unregister -> " + ok);
            }
        }

        internal static void D11()
        {
            AbstractInteractable i = Targets.LookedAt();
            if (i == null) { H.Log("D11 no target"); return; }
            H.Log("D11 " + H.Name(i) + " under " + H.Name(i.transform.parent) + " -> " + InteractionGate.Classify(i));
        }

        internal static void D12()
        {
            RpcProbeOn = !RpcProbeOn;
            RpcContext.Enable();
            H.Log("D12 RpcContext probe " + (RpcProbeOn ? "on" : "off") + " (hooks installed " + RpcContext.Installed + ")");
        }

        internal static void Dump()
        {
            foreach (Toggle t in Toggles) H.Log("S1 " + t.Id + " " + t.Label + " " + (t.On ? "on" : "off"));
            H.Log("S1 D12 RpcContext probe " + (RpcProbeOn ? "on" : "off") + ", hooks installed " + RpcContext.Installed +
                  ", gates registered " + H.Join(InteractionGate.Registered));
        }
    }

    /// <summary>D12: logs the RPC context of each power drain switch request this client runs.</summary>
    [HarmonyPatch(typeof(PowerDrain), nameof(PowerDrain.RequestSetPowerState))]
    internal static class PowerDrainRequestProbe
    {
        private static void Postfix(PowerDrain __instance, bool setToOn)
        {
            if (!Gates.RpcProbeOn) return;
            H.Safe("D12 probe", () =>
            {
                PhotonView view = __instance != null ? __instance.photonView : null;
                H.Log("D12 PowerDrain request: source " + RpcContext.Source + ", sender actor " + RpcContext.SenderActor +
                      ", view " + RpcContext.ViewId + ", absent " + (view != null && RpcContext.FromAbsentPlayer(view)) +
                      " (" + H.Name(__instance) + ", on " + setToOn + ")");
            });
        }
    }
}
