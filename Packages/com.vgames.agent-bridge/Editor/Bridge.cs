using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VGames.AgentBridge
{
    /// <summary>
    /// Lets Claude agents work with the OPEN Editor through the Unity Pipeline CLI (<c>unity command eval</c>), so the
    /// human never has to close the project: run tests, play the game for a few seconds and collect console errors,
    /// record that play with Unity Recorder. Every call starts a job and returns at once; the result is written to
    /// <c>Temp/AgentBridge/&lt;id&gt;.json</c>. Job state lives in <see cref="SessionState"/>, so it survives the domain
    /// reload of entering play mode. The studio script <c>tools/unity-agent.mjs</c> starts jobs and waits for results.
    /// </summary>
    [InitializeOnLoad]
    public static class Bridge
    {
        public const string ResultDir = "Temp/AgentBridge";
        private const string PlayKey = "VGames.AgentBridge.Play";
        private const string PlayStartKey = "VGames.AgentBridge.PlayStart";
        private const string PlayPhaseKey = "VGames.AgentBridge.PlayPhase";

        /// <summary>Set by the optional recording assembly (compiled only with com.unity.recorder):
        /// start (output path without extension, width, height) → handle; stop; still writing the file.</summary>
        public static Func<string, int, int, object> StartRecorder;
        public static Action<object> StopRecorder;
        public static Func<object, bool> IsRecorderBusy;

        private static readonly List<string> Errors = new List<string>();
        private static int _warnings;
        private static object _recorder;

        static Bridge()
        {
            Application.logMessageReceived += OnLog;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += OnUpdate;
            TestJobs.Init();
        }

        /// <summary>Editor state as JSON: playing, compiling, recorder available, active scene.</summary>
        public static string Status() => new Json()
            .Add("playing", EditorApplication.isPlaying).Add("compiling", EditorApplication.isCompiling)
            .Add("recorder", StartRecorder != null).Add("scene", SceneManager.GetActiveScene().path)
            .Add("unity", Application.unityVersion).ToString();

        /// <summary>Starts EditMode or PlayMode tests; <paramref name="filter"/> is a regex on namespace/class/test name.</summary>
        public static string RunTests(string mode, string filter, string id) => TestJobs.Run(mode, filter, id);

        /// <summary>Enters play mode (opening <paramref name="scene"/> first when given and the open scene has no unsaved
        /// changes), plays for <paramref name="seconds"/>, records it when <paramref name="record"/>, collects errors,
        /// exits play mode. A play mode already running is used as it is.</summary>
        public static string Play(float seconds, string scene, bool record, string id, int width = 720, int height = 1560)
        {
            if (EditorApplication.isCompiling) return "error: the Editor is compiling, try again in a moment";
            if (!string.IsNullOrEmpty(SessionState.GetString(PlayKey, ""))) return "error: another play job is running";
            if (record && StartRecorder == null) return "error: recorder-missing (add com.unity.recorder to Packages/manifest.json)";
            if (!EditorApplication.isPlaying && !string.IsNullOrEmpty(scene))
            {
                Scene active = SceneManager.GetActiveScene();
                if (active.path != scene)
                {
                    if (!File.Exists(scene)) return $"error: scene not found: {scene}";
                    if (active.isDirty) return "error: scene-dirty (the open scene has unsaved changes; the human must save it first)";
                    EditorSceneManager.OpenScene(scene);
                }
            }
            SessionState.SetString(PlayKey, string.Join("|", id, seconds.ToString(CultureInfo.InvariantCulture), record ? "1" : "0", width, height));
            SessionState.SetString(PlayPhaseKey, "waiting");
            Errors.Clear(); _warnings = 0;
            if (EditorApplication.isPlaying) Begin();
            else EditorApplication.EnterPlaymode();
            return "started " + id;
        }

        private static string[] Job => SessionState.GetString(PlayKey, "").Split('|');
        private static bool HasJob => !string.IsNullOrEmpty(SessionState.GetString(PlayKey, ""));

        private static void OnLog(string message, string stack, LogType type)
        {
            if (!HasJob || !EditorApplication.isPlaying) return;
            if (type == LogType.Warning) { _warnings++; return; }
            if (type == LogType.Log || Errors.Count >= 50) return;
            string firstStackLine = (stack ?? "").Split('\n')[0].Trim();
            Errors.Add($"{type}: {message}{(firstStackLine.Length > 0 ? " @ " + firstStackLine : "")}");
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (!HasJob) return;
            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetString(PlayPhaseKey, "") == "waiting") Begin();
            // The human stopped play mode before the time was up: write what we have.
            if (change == PlayModeStateChange.ExitingPlayMode && SessionState.GetString(PlayPhaseKey, "") == "playing") Finish(true);
        }

        private static void Begin()
        {
            string[] j = Job;
            SessionState.SetFloat(PlayStartKey, (float)EditorApplication.timeSinceStartup);
            SessionState.SetString(PlayPhaseKey, "playing");
            if (j[2] == "1" && StartRecorder != null)
            {
                try { _recorder = StartRecorder(VideoPath(j[0]), int.Parse(j[3]), int.Parse(j[4])); }
                catch (Exception e) { Errors.Add("Recorder: " + e.Message); _recorder = null; }
            }
        }

        private static void OnUpdate()
        {
            if (!HasJob || !EditorApplication.isPlaying) return;
            string phase = SessionState.GetString(PlayPhaseKey, "");
            float seconds = float.Parse(Job[1], CultureInfo.InvariantCulture);
            if (phase == "playing" && EditorApplication.timeSinceStartup - SessionState.GetFloat(PlayStartKey, 0f) >= seconds)
            {
                SessionState.SetString(PlayPhaseKey, "stopping");
                if (_recorder != null) StopRecorder?.Invoke(_recorder);
            }
            // Wait for the recorder to finish writing the file before leaving play mode.
            if (phase == "stopping" && (_recorder == null || IsRecorderBusy == null || !IsRecorderBusy(_recorder))) Finish(false);
        }

        private static void Finish(bool stoppedByHuman)
        {
            string[] j = Job;
            if (_recorder != null && stoppedByHuman) StopRecorder?.Invoke(_recorder);
            bool recorded = _recorder != null;
            string video = recorded ? Path.GetFullPath(VideoPath(j[0]) + ".mp4") : "";
            var json = new Json().Add("id", j[0]).Add("kind", "play").Add("done", true).Add("stoppedByHuman", stoppedByHuman)
                .Add("scene", SceneManager.GetActiveScene().path).Add("seconds", j[1]).Add("errorCount", Errors.Count).Add("warningCount", _warnings)
                .Add("errors", Errors).Add("video", video);
            WriteResult(j[0], json.ToString());
            _recorder = null;
            SessionState.EraseString(PlayKey); SessionState.EraseString(PlayPhaseKey); SessionState.EraseFloat(PlayStartKey);
            if (!stoppedByHuman && EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
        }

        private static string VideoPath(string id) => Path.Combine("Recordings", "agent_" + id);

        internal static void WriteResult(string id, string json)
        {
            Directory.CreateDirectory(ResultDir);
            string path = Path.Combine(ResultDir, id + ".json"), tmp = path + ".tmp";
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path); // whole file at once: the waiting script never reads half a result
        }
    }
}
