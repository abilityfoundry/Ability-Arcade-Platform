using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

/// <summary>
/// Runs Phase 1 EditMode tests in the already-open Editor.
/// Drop an empty file at Temp/xogo-run-editmode-tests, or use the menu item.
/// Results are written to Temp/xogo-editmode-test-results.txt.
/// </summary>
[InitializeOnLoad]
public static class XogoPhase1TestRunner
{
    public const string RequestPath = "Temp/xogo-run-editmode-tests";
    public const string ResultPath = "Temp/xogo-editmode-test-results.txt";

    private static bool _running;

    static XogoPhase1TestRunner()
    {
        EditorApplication.update += Tick;
    }

    private static void Tick()
    {
        if (_running || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (!File.Exists(RequestPath))
        {
            return;
        }

        try
        {
            File.Delete(RequestPath);
        }
        catch (IOException)
        {
            return;
        }

        Run();
    }

    [MenuItem("Xogo/Tests/Run Phase 1 EditMode Tests")]
    public static void Run()
    {
        if (_running)
        {
            return;
        }

        _running = true;
        Directory.CreateDirectory("Temp");
        File.WriteAllText(ResultPath, "RUNNING\n");

        var api = ScriptableObject.CreateInstance<TestRunnerApi>();
        api.RegisterCallbacks(new ResultWriter());
        api.Execute(new ExecutionSettings(new Filter
        {
            testMode = TestMode.EditMode,
            testNames = new[]
            {
                "PlayerSaveAndSessionTests",
                "GameDataPlayerSaveAdapterTests",
                "CloudSyncQueueTests",
                "PersistenceBootstrapTests",
                "GameManagerExecutionOrderTests"
            }
        }));
    }

    private sealed class ResultWriter : ICallbacks
    {
        private readonly StringBuilder _log = new StringBuilder();

        public void RunStarted(ITestAdaptor testsToRun)
        {
            _log.AppendLine("RUN_STARTED " + testsToRun.Name);
        }

        public void TestStarted(ITestAdaptor test)
        {
        }

        public void TestFinished(ITestResultAdaptor result)
        {
            if (result.HasChildren)
            {
                return;
            }

            _log.Append(result.TestStatus);
            _log.Append(' ');
            _log.Append(result.FullName);
            _log.Append(" duration=");
            _log.Append(result.Duration.ToString("0.000"));
            _log.AppendLine();
            if (!string.IsNullOrEmpty(result.Message))
            {
                _log.AppendLine(result.Message);
            }

            if (!string.IsNullOrEmpty(result.StackTrace))
            {
                _log.AppendLine(result.StackTrace);
            }
        }

        public void RunFinished(ITestResultAdaptor result)
        {
            _log.Append("RUN_FINISHED status=");
            _log.Append(result.TestStatus);
            _log.Append(" passed=");
            _log.Append(result.PassCount);
            _log.Append(" failed=");
            _log.Append(result.FailCount);
            _log.Append(" skipped=");
            _log.Append(result.SkipCount);
            _log.AppendLine();
            File.WriteAllText(ResultPath, _log.ToString());
            _running = false;
            Debug.Log("[XogoPhase1TestRunner]\n" + _log);
        }
    }
}
