using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using BepInEx;
using BepInEx.Logging;
using Photon.Pun;

namespace EctypeTestHarness
{
    /// <summary>
    /// The one way the harness writes a line: "[Harness] ..." to the BepInEx log, and the same
    /// line with the time and the local actor appended to BepInEx/TestHarness.log.
    /// </summary>
    internal static class H
    {
        internal static ManualLogSource Source;
        private static string _file;
        private static bool _fileFailed;

        internal static void Log(string message)
        {
            string line = "[Harness] " + message;
            if (Source != null) Source.LogInfo(line);
            Append(line);
        }

        /// <summary>A locally judged outcome: the line ends PASS or FAIL (expected ...).</summary>
        internal static void Verdict(string message, bool pass, string expected)
        {
            Log(message + (pass ? " PASS" : " FAIL (expected " + expected + ")"));
        }

        /// <summary>Runs a button handler, a callback or a patch body. An exception is logged as
        /// "[Harness] &lt;id&gt; threw: ..." and never reaches the game.</summary>
        internal static void Safe(string id, Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                try { Log(id + " threw: " + e); } catch { }
            }
        }

        internal static int LocalActor
        {
            get
            {
                try { return PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : 0; }
                catch { return 0; }
            }
        }

        private static void Append(string line)
        {
            if (_fileFailed) return;
            try
            {
                if (_file == null) _file = Path.Combine(Paths.BepInExRootPath, "TestHarness.log");
                File.AppendAllText(_file, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") +
                                          " actor " + LocalActor + " " + line + Environment.NewLine,
                                   Encoding.UTF8);
            }
            catch (Exception e)
            {
                _fileFailed = true;
                if (Source != null) Source.LogWarning("[Harness] TestHarness.log not writable: " + e.Message);
            }
        }

        internal static string Name(UnityEngine.Object o)
        {
            if ((object)o == null) return "none";
            try { return o != null ? o.name + " (" + o.GetType().Name + ")" : "destroyed"; }
            catch { return "?"; }
        }

        internal static string F(float v) { return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }

        internal static string Join<T>(IEnumerable<T> items)
        {
            return "[" + string.Join(", ", ToStrings(items)) + "]";
        }

        private static IEnumerable<string> ToStrings<T>(IEnumerable<T> items)
        {
            if (items == null) yield break;
            foreach (T t in items) yield return t == null ? "null" : t.ToString();
        }
    }

    /// <summary>
    /// Watches the framework's own log lines, so a verdict can name the refusal or warning the
    /// framework wrote for a harness registration. Keeps the "Ectype:" lines it has seen.
    /// </summary>
    internal sealed class FrameworkLogWatch : ILogListener
    {
        internal static readonly FrameworkLogWatch Instance = new FrameworkLogWatch();
        private readonly List<string> _lines = new List<string>();
        private int _dropped;
        internal int Contract = -1;

        internal static void Install()
        {
            if (!Logger.Listeners.Contains(Instance)) Logger.Listeners.Add(Instance);
        }

        public void LogEvent(object sender, LogEventArgs eventArgs)
        {
            try
            {
                string text = eventArgs.Data as string ?? (eventArgs.Data != null ? eventArgs.Data.ToString() : null);
                if (text == null || !text.StartsWith("Ectype", StringComparison.Ordinal)) return;
                lock (_lines)
                {
                    if (_lines.Count > 4000) { _lines.RemoveRange(0, 1000); _dropped += 1000; }
                    _lines.Add(text);
                }
                int at = text.IndexOf("network contract ", StringComparison.Ordinal);
                if (at >= 0 && Contract < 0)
                {
                    int n = 0, i = at + "network contract ".Length;
                    while (i < text.Length && char.IsDigit(text[i])) n = n * 10 + (text[i++] - '0');
                    if (n > 0) Contract = n;
                }
            }
            catch { }
        }

        /// <summary>Index of the next line, to read only what a call logged.</summary>
        internal int Mark { get { lock (_lines) return _dropped + _lines.Count; } }

        /// <summary>The first line since <paramref name="from"/> (a <see cref="Mark"/>, 0 for
        /// every line kept) holding every fragment.</summary>
        internal string Find(int from, params string[] fragments)
        {
            lock (_lines)
            {
                for (int i = Math.Max(0, from - _dropped); i < _lines.Count; i++)
                {
                    bool all = true;
                    foreach (string f in fragments)
                        if (_lines[i].IndexOf(f, StringComparison.Ordinal) < 0) { all = false; break; }
                    if (all) return _lines[i];
                }
            }
            return null;
        }

        public void Dispose() { }
    }
}
