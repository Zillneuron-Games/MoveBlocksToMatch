using System;
using System.IO;
using System.Text;
using NUnit.Framework.Interfaces;
using UnityEngine;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(TestResultsLogWriter))]

/// <summary>
/// Writes a plain-text summary of every EditMode run (counts, per-test status, duration, messages and test output)
/// to Logs/EditModeTestResults.txt in the project folder, so results can be reviewed without reading the Test Runner UI.
/// Logs/ is the Editor's own log folder and is not part of the build.
/// </summary>
public class TestResultsLogWriter : ITestRunCallback
{
    public void RunStarted(ITest testsToRun)
    {
    }

    public void TestStarted(ITest test)
    {
    }

    public void TestFinished(ITestResult result)
    {
    }

    public void RunFinished(ITestResult result)
    {
        try
        {
            var text = new StringBuilder();
            text.AppendLine($"EditMode run finished {DateTime.Now:yyyy-MM-dd HH:mm:ss}  Unity {Application.unityVersion}");
            text.AppendLine($"Result: {result.ResultState}  passed {result.PassCount}  failed {result.FailCount}  skipped {result.SkipCount}  inconclusive {result.InconclusiveCount}  duration {result.Duration:F1}s");
            text.AppendLine();
            AppendLeaves(result, text);

            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "EditModeTestResults.txt"), text.ToString());
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private static void AppendLeaves(ITestResult result, StringBuilder text)
    {
        if (result.HasChildren)
        {
            foreach (ITestResult child in result.Children)
            {
                AppendLeaves(child, text);
            }

            return;
        }

        text.AppendLine($"{result.ResultState.Status,-12} {result.Duration,8:F2}s  {result.FullName}");
        if (!string.IsNullOrEmpty(result.Message))
        {
            text.AppendLine("    message: " + result.Message.Trim().Replace("\n", "\n             "));
        }

        if (!string.IsNullOrEmpty(result.Output))
        {
            text.AppendLine("    output:  " + result.Output.Trim().Replace("\n", "\n             "));
        }
    }
}
