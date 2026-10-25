namespace EctypeTestHarness
{
    /// <summary>Every identifier the harness hands the framework: "&lt;plugin GUID&gt;/&lt;name&gt;".</summary>
    internal static class Ids
    {
        internal const string Guid = Plugin.PLUGIN_GUID;
        internal static string Of(string name) { return Guid + "/" + name; }

        // Enemy statuses.
        internal static readonly string HostileSlow = Of("hostile-slow");        // B1, B2
        internal static readonly string Friendly = Of("friendly");               // B3, B4
        internal static readonly string Volley = Of("volley");                   // B5, B7
        internal static readonly string Suspend = Of("suspend");                 // B8
        internal const int DoorKeys = 8;
        internal static string DoorAccess(int team) { return Of("door-access-" + (((team % DoorKeys) + DoorKeys) % DoorKeys)); } // B9
        internal static readonly string Sabotage = Of("sabotage");               // B10-B13, B17
        internal static readonly string Tagged = Of("tagged");                   // B14
        internal static readonly string TargetForce = Of("target-force");        // B15

        // Character statuses.
        internal static readonly string Guard = Of("guard");                     // C1
        internal static readonly string Slow = Of("slow");                       // C2-C4
        internal static readonly string SlowSeated = Of("slow-refuses-seated");  // C5
        internal static readonly string Punch = Of("punch");                     // C6
        internal static readonly string ReachBuff = Of("reach-buff");            // C7
        internal static readonly string MasterOnly = Of("master-only");          // C8

        // Session data, host values, host room values.
        internal static readonly string SessionCounter = Of("session-counter");  // E1
        internal static readonly string Choices = Of("choices");                 // E3, E5, E6
        internal static readonly string PairA = Of("pair-a");                    // E4
        internal static readonly string PairB = Of("pair-b");                    // E4
        internal static readonly string HullFactor = Of("hull-factor");          // F5 value and contribution
        internal static readonly string CharHpFactor = Of("character-hp-factor"); // F6
        internal static readonly string Reach = Of("reach");                     // F7

        // Mod stats from the harness's own stats file.
        internal static readonly string SupplyDropInterval = Of("SupplyDropInterval");
        internal static readonly string ProbeField = Of("ProbeField");
        internal static readonly string ShipProbe = Of("ShipProbe");

        // Content (hand-picked GUIDs, identical on every client, never changed).
        internal const string HeatsinkGuid = "4a5e7c1d2b3f4e6a8c9d0e1f2a3b4c5d";   // G1
        internal const string TerminalGuid = "4a5e7c1d2b3f4e6a8c9d0e1f2a3b4c5e";   // G2
        internal const string RoleId = "jack.voidcrew.ectype.testharness.tester";  // H2
    }
}
