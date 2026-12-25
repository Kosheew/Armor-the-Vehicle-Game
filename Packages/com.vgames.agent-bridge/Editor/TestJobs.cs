using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace VGames.AgentBridge
{
    /// <summary>
    /// Test Runner jobs for <see cref="Bridge"/>. The callbacks are registered again after every domain reload, and the
    /// job id lives in <see cref="SessionState"/>, so a PlayMode run (which reloads the domain) still reports its result.
    /// </summary>
    internal static class TestJobs
    {
        internal const string TestKey = "VGames.AgentBridge.Test";
        private static TestRunnerApi _api;

        internal static void Init()
        {
            _api = ScriptableObject.CreateInstance<TestRunnerApi>();
            _api.hideFlags = HideFlags.HideAndDontSave;
            _api.RegisterCallbacks(new TestReporter());
        }

        internal static string Run(string mode, string filter, string id)
        {
            if (EditorApplication.isPlaying) return "error: exit play mode before running tests";
            if (EditorApplication.isCompiling) return "error: the Editor is compiling, try again in a moment";
            if (!string.IsNullOrEmpty(SessionState.GetString(TestKey, ""))) return "error: another test job is running";
            var filterSettings = new Filter { testMode = mode == "PlayMode" ? TestMode.PlayMode : TestMode.EditMode };
            if (!string.IsNullOrEmpty(filter)) filterSettings.groupNames = new[] { filter };
            SessionState.SetString(TestKey, id);
            _api.Execute(new ExecutionSettings(filterSettings));
            return "started " + id;
        }
    }
}
