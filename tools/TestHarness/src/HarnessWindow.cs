using System;

using CG.Game.Player;
using CG.Input;
using Opsive.Shared.StateSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EctypeTestHarness
{
    /// <summary>
    /// The harness window, one tab per catalogue letter. While it is open the cursor shows and
    /// the local character's input is off, the way the game's own debug menu does it: a cursor
    /// request through the game's cursor service, and the Opsive "Inactive" state on the
    /// local player. Closing it withdraws both. Tab S sits in a side panel beside every tab.
    /// </summary>
    internal sealed class HarnessWindow : MonoBehaviour, IShowCursorSource
    {
        private static readonly string[] Tabs = { "A", "B", "C", "D", "E", "F", "G", "H" };
        private const int WindowId = 0x45544853;   // "ETHS"

        private bool _open;
        private int _tab;
        private Rect _rect = new Rect(40, 40, 760, 600);
        private Vector2 _scroll;
        private GameObject _inactivated;
        private bool _cursorShown;

        private float _startedAt;
        private bool _loadedLogged, _settled;
        private float _nextSettleCheck;

        private void Awake() { _startedAt = Time.unscaledTime; }

        private void Update()
        {
            H.Safe("window update", () =>
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && Plugin.ToggleKey.Value != Key.None && kb[Plugin.ToggleKey.Value].wasPressedThisFrame)
                    SetOpen(!_open);
                if (_open && _inactivated == null && Targets.Me != null) SetPlayerInput(false);
            });
            H.Safe("scheduler", Scheduler.Update);
            H.Safe("E4/E6", Values.Update);
            H.Safe("F5/F6 watch", Stats.Update);
            H.Safe("content", Content.Tick);
            H.Safe("start-up", StartUpLines);
        }

        /// <summary>"[Harness] loaded ..." once the framework names its network contract, then
        /// the registration summary once every start-up registration has settled.</summary>
        private void StartUpLines()
        {
            float age = Time.unscaledTime - _startedAt;
            if (!_loadedLogged && (FrameworkLogWatch.Instance.Contract > 0 || age > 30f))
            {
                _loadedLogged = true;
                H.Log("loaded " + Plugin.PLUGIN_VERSION + " (framework " + Plugin.FrameworkVersion + ", contract " + State.Contract + ")");
            }
            if (_settled || Time.unscaledTime < _nextSettleCheck) return;
            _nextSettleCheck = Time.unscaledTime + 1f;
            bool final = age > 180f;
            string summary = Registrations.Summary(final);
            if (summary == null) return;
            _settled = true;
            H.Log("registrations: " + summary + (final ? " (after 180 s)" : ""));
        }

        private void SetOpen(bool open)
        {
            if (_open == open) return;
            _open = open;
            SetPlayerInput(!open);
        }

        private void SetPlayerInput(bool enabled)
        {
            try
            {
                if (!enabled)
                {
                    Player me = Targets.Me;
                    if (me != null) { StateManager.SetState(me.gameObject, "Inactive", true); _inactivated = me.gameObject; }
                    if (!_cursorShown) { CursorUtility.ShowCursor(this, true); _cursorShown = true; }
                }
                else
                {
                    if (_inactivated != null) StateManager.SetState(_inactivated, "Inactive", false);
                    _inactivated = null;
                    if (_cursorShown) { CursorUtility.ShowCursor(this, false); _cursorShown = false; }
                }
            }
            catch (Exception e)
            {
                H.Log("window input state threw: " + e);
            }
        }

        private void OnDestroy() { if (_open) SetPlayerInput(true); }

        private void OnGUI()
        {
            H.Safe("E4 OnGUI", Values.OnGUI);
            if (!_open) return;
            try
            {
                _rect = GUILayout.Window(WindowId, _rect, Draw, "Ectype Test Harness  " + State.Title);
            }
            catch (Exception e)
            {
                H.Log("window threw: " + e);
                _open = false;
                SetPlayerInput(true);
            }
        }

        private void Draw(int id)
        {
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical(GUILayout.Width(190));
            TabS();
            GUILayout.EndVertical();
            GUILayout.BeginVertical();
            _tab = GUILayout.Toolbar(_tab, Tabs);
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(520));
            switch (Tabs[_tab])
            {
                case "A": TabA(); break;
                case "B": TabB(); break;
                case "C": TabC(); break;
                case "D": TabD(); break;
                case "E": TabE(); break;
                case "F": TabF(); break;
                case "G": TabG(); break;
                case "H": TabH(); break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Close (" + Plugin.ToggleKey.Value + ")")) SetOpen(false);
            GUI.DragWindow();
        }

        private static void Button(string id, string label, Action action)
        {
            if (GUILayout.Button(id + "  " + label)) H.Safe(id, action);
        }

        private static string OnOff(bool on) { return on ? "  [ON]" : "  [off]"; }

        private static void TabS()
        {
            GUILayout.Label(State.Title);
            Button("S1", "Dump state", State.S1);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Row id", GUILayout.Width(50));
            State.RowId = GUILayout.TextField(State.RowId ?? "", 32);
            GUILayout.EndHorizontal();
            Button("S2", "Mark", State.S2);
            GUILayout.Label("Harness-spawned objects: " + Spawns.Count);
            Button("S3", "Clear harness instantiated objects", Spawns.Clear);
        }

        private static void TabA()
        {
            Button("A1", "Bad ids (unreleased APIs)", Identifiers.A1);
            Button("A2", "Old-style ids (released APIs)", Identifiers.A2);
        }

        private static void TabB()
        {
            Button("B1", "Hostile slow on nearest NPC", Statuses.B1);
            Button("B2", "Hostile slow on own ship", Statuses.B2);
            Button("B3", "Friendly status on own ship", Statuses.B3);
            Button("B4", "Friendly status on nearest NPC", Statuses.B4);
            Button("B5", "Coalesced volley (10 in one frame)", Statuses.B5);
            Button("B6", "Remove on nearest NPC", Statuses.B6);
            Button("B7", "Apply then remove within the window", Statuses.B7);
            Button("B8", "Suspend abilities on nearest NPC", Statuses.B8);
            GUILayout.BeginHorizontal();
            GUILayout.Label("B9 tag (empty: my team " + Targets.MyTeam + ")", GUILayout.Width(220));
            Statuses.B9TeamText = GUILayout.TextField(Statuses.B9TeamText ?? "", 4);
            GUILayout.EndHorizontal();
            Button("B9", "Door access (MasterOnly), tag " + Statuses.B9Team(), Statuses.B9);
            Button("B10", "Sabotage nearest power drain", Statuses.B10);
            Button("B11", "Sabotage two drains together", Statuses.B11);
            Button("B12", "Remove then re-apply", Statuses.B12);
            Button("B13", "Re-apply inside the removal callback", Statuses.B13);
            Button("B14", "Tags 1, 1, 2 in one window", Statuses.B14);
            Button("B15", "TargetForce status", Statuses.B15);
            Button("B16", "List live statuses", Statuses.B16);
            Button("B17", "Forge a MasterOnly part apply", Statuses.B17);
        }

        private static void TabC()
        {
            Button("C1", "Guard on self", Characters.C1);
            Button("C2", "Request slow", Characters.C2);
            Button("C3", "Request twice within 2 s", Characters.C3);
            Button("C4", "Request 10 times, 2.1 s apart", Characters.C4);
            Button("C5", "Request (refuses seated)", Characters.C5);
            Button("C6", "Punch", Characters.C6);
            Button("C7", "Reach buff as a character status", Characters.C7);
            Button("C8", "MasterOnly status", Characters.C8);
        }

        private static void TabD()
        {
            foreach (Gates.Toggle t in Gates.Toggles)
            {
                Gates.Toggle captured = t;
                Button(t.Id, t.Label + OnOff(t.On), () => Gates.Flip(captured));
            }
            Button("D11", "Classify", Gates.D11);
            Button("D12", "RpcContext probe" + OnOff(Gates.RpcProbeOn), Gates.D12);
        }

        private static void TabE()
        {
            Button("E1", "Session data counter", Values.E1);
            Button("E2", "ArrivalSpread +50", () => Values.E2(50f));
            Button("E2", "ArrivalSpread -50", () => Values.E2(-50f));
            Button("E3", "Next choices", Values.E3);
            Button("E4", "Two values, one frame", Values.E4);
            Button("E5", "Forge once", Values.E5);
            Button("E6", "Forge flood" + OnOff(Values.ForgeFlood), Values.E6);
            Button("E7", "Make me master", Values.E7);
        }

        private static void TabF()
        {
            Button("F1", "Stats readout", Stats.F1);
            Button("F2", "Session contribution" + OnOff(Registrations.SessionContributionOn), Stats.F2);
            Button("F3", "Contribute now", Stats.F3);
            Button("F4", "Contribute on a client", Stats.F4);
            GUILayout.Label("F5 hull factor now " + H.F(Registrations.HullFactor.Value) + "x");
            GUILayout.BeginHorizontal();
            Button("F5", "1x", () => Stats.F5(1f));
            Button("F5", "2x", () => Stats.F5(2f));
            Button("F5", "4x", () => Stats.F5(4f));
            GUILayout.EndHorizontal();
            GUILayout.Label("F6 character max HP factor now " + H.F(Registrations.CharHpFactor.Value) + "x");
            GUILayout.BeginHorizontal();
            Button("F6", "1x", () => Stats.F6(1f));
            Button("F6", "2x", () => Stats.F6(2f));
            GUILayout.EndHorizontal();
            Button("F7", "Reach 1.2x" + OnOff(Registrations.Reach.Value), Stats.F7);
            GUILayout.Label("F8 (start-up) Harness Surge " + (Registrations.Surge != null ? Registrations.Surge.State.ToString() : "?") +
                            ", vanilla-GUID copy " + (Registrations.VanillaCopy != null ? Registrations.VanillaCopy.State.ToString() : "not yet"));
        }

        private static void TabG()
        {
            GUILayout.Label("G1 (start-up) Harness Heatsink " + (Registrations.Heatsink != null ? Registrations.Heatsink.State.ToString() : "not yet"));
            GUILayout.Label("G2 (start-up) Harness Terminal " + (Registrations.Terminal != null ? Registrations.Terminal.State.ToString() : "not yet"));
            Button("G3", "ModContent dump", Content.G3);
            Button("G4", "Grant 200 alloys (host)", Content.G4);
        }

        private static void TabH()
        {
            Button("H1", "Topology", State.H1);
            GUILayout.Label("H2 (start-up) Harness Tester role " + Ids.RoleId);
        }
    }
}
