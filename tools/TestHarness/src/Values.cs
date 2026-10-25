using System.Collections.Generic;

using Ectype;
using ExitGames.Client.Photon;
using Photon.Pun;
using UnityEngine;

namespace EctypeTestHarness
{
    /// <summary>Tab E: session data, the host value and host room values.</summary>
    internal static class Values
    {
        private static readonly System.Random Rng = new System.Random();
        private static int _e4Gen;
        private static int _e4UpdateFrame = -1, _e4GuiFrame = -1;
        internal static bool ForgeFlood;   // E6

        private static string Who
        {
            get { return PhotonNetwork.InRoom ? (PhotonNetwork.IsMasterClient ? "host" : "client") : "no room"; }
        }

        internal static void E1()
        {
            int v;
            bool has = SessionData.TryGetCurrent(Ids.SessionCounter, out v);
            H.Log("E1 current " + (has ? v.ToString() : "none") + " (session " + SessionData.SessionId + ", " + Who + ")");
        }

        internal static void E2(float delta)
        {
            if (PhotonNetwork.InRoom && !PhotonNetwork.IsMasterClient)
            {
                H.Log("E2 " + (delta > 0 ? "+" : "") + H.F(delta) + " not pressed on the host: this client's config changes, " +
                      "its Value stays the host's " + H.F(Registrations.ArrivalSpread.Value));
            }
            Registrations.ArrivalSpreadEntry.Value += delta;
            H.Log("E2 config ArrivalSpread set to " + H.F(Registrations.ArrivalSpreadEntry.Value) + "; Value " +
                  H.F(Registrations.ArrivalSpread.Value) + " (" + Registrations.ArrivalSpread.Source + ")");
        }

        internal static void E3()
        {
            Choices old = Registrations.ChoicesValue.Value;
            Choices next = new Choices { Count = (old != null ? old.Count : 0) + 1 };
            for (int i = 0; i < 3; i++) next.Slots.Add(Rng.Next(0, 10));
            bool ok = Registrations.ChoicesValue.Set(next);
            H.Verdict("E3 choices " + next + " -> Set " + ok, ok == PhotonNetwork.IsMasterClient,
                      PhotonNetwork.IsMasterClient ? "true on the host" : "false on a client");
        }

        /// <summary>E4: the next frame sets one value in Update and the other in OnGUI.</summary>
        internal static void E4()
        {
            _e4Gen = Mathf.Max(Registrations.PairA.Value, Registrations.PairB.Value) + 1;
            _e4UpdateFrame = Time.frameCount + 1;
            H.Log("E4 armed: generation " + _e4Gen + " at frame " + _e4UpdateFrame + " (" + Who + ")");
        }

        internal static void Update()
        {
            if (_e4UpdateFrame == Time.frameCount)
            {
                _e4UpdateFrame = -1;
                bool ok = Registrations.PairA.Set(_e4Gen);
                _e4GuiFrame = Time.frameCount;
                H.Log("E4 set a=" + _e4Gen + " in Update, frame " + Time.frameCount + " -> " + ok);
            }
            if (ForgeFlood) Forge("E6", false);
        }

        internal static void OnGUI()
        {
            if (_e4GuiFrame != Time.frameCount) return;
            _e4GuiFrame = -1;
            bool ok = Registrations.PairB.Set(_e4Gen);
            H.Log("E4 set b=" + _e4Gen + " in OnGUI, frame " + Time.frameCount + " -> " + ok);
        }

        /// <summary>A direct write of E3's room property, as a client that is not the host.</summary>
        internal static void Forge(string id, bool log)
        {
            if (!PhotonNetwork.InRoom) { if (log) H.Log(id + " no room"); return; }
            Hashtable props = new Hashtable { { "Ectype.Value:" + Ids.Choices, "{\"Count\":999,\"Slots\":[9,9,9]}" } };
            bool sent = PhotonNetwork.CurrentRoom.SetCustomProperties(props);
            if (log) H.Log(id + " wrote Ectype.Value:" + Ids.Choices + " directly as actor " + H.LocalActor + " -> " + sent +
                           "; Value here " + Registrations.ChoicesValue.Value);
        }

        internal static void E5() { Forge("E5", true); }

        internal static void E6()
        {
            ForgeFlood = !ForgeFlood;
            H.Log("E6 forge flood " + (ForgeFlood ? "on (a write every frame)" : "off") + "; Value here " + Registrations.ChoicesValue.Value);
        }

        internal static void E7()
        {
            if (!PhotonNetwork.InRoom) { H.Log("E7 no room"); return; }
            bool ok = PhotonNetwork.CurrentRoom.SetMasterClient(PhotonNetwork.LocalPlayer);
            H.Log("E7 SetMasterClient(actor " + H.LocalActor + ") -> " + ok);
        }

        internal static void Dump()
        {
            E1();
            H.Log("S1 E2 ArrivalSpread " + H.F(Registrations.ArrivalSpread.Value) + " (" + Registrations.ArrivalSpread.Source +
                  ", from host " + Registrations.ArrivalSpread.IsFromHost + ", key " + Registrations.ArrivalSpread.Key + ")");
            H.Log("S1 E3 choices " + Registrations.ChoicesValue.Value + " (has value " + Registrations.ChoicesValue.HasValue +
                  ", can set " + Registrations.ChoicesValue.CanSet + ")");
            H.Log("S1 E4 a=" + Registrations.PairA.Value + " b=" + Registrations.PairB.Value + "; E6 flood " + ForgeFlood);
        }
    }
}
