using System.Collections.Generic;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;

namespace VGames.AgentBridge
{
    /// <summary>Writes the result of the bridge's test job to <c>Temp/AgentBridge/&lt;id&gt;.json</c>. Runs the human
    /// starts from the Test Runner window are ignored (no job id).</summary>
    internal sealed class TestReporter : ICallbacks
    {
        public void RunStarted(ITestAdaptor testsToRun) { }
        public void TestStarted(ITestAdaptor test) { }
        public void TestFinished(ITestResultAdaptor result) { }

        public void RunFinished(ITestResultAdaptor result)
        {
            string id = SessionState.GetString(TestJobs.TestKey, "");
            if (string.IsNullOrEmpty(id)) return;
            var failures = new List<string>();
            Collect(result, failures);
            Bridge.WriteResult(id, new Json().Add("id", id).Add("kind", "tests").Add("done", true)
                .Add("passed", result.PassCount).Add("failed", result.FailCount).Add("skipped", result.SkipCount)
                .Add("inconclusive", result.InconclusiveCount).Add("seconds", result.Duration).Add("failures", failures).ToString());
            SessionState.EraseString(TestJobs.TestKey);
        }

        private static void Collect(ITestResultAdaptor r, List<string> failures)
        {
            if (r.HasChildren) { foreach (ITestResultAdaptor child in r.Children) Collect(child, failures); return; }
            if (r.TestStatus == TestStatus.Failed && failures.Count < 30) failures.Add($"{r.FullName}: {(r.Message ?? "").Trim()}");
        }
    }
}
