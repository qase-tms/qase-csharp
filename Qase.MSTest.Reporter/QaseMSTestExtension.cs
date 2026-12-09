using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Testing.Platform.Extensions;
using Microsoft.Testing.Platform.Extensions.Messages;
using Microsoft.Testing.Platform.Extensions.TestHost;
using Microsoft.Testing.Platform.Services;
using Microsoft.Testing.Platform.TestHost;
using Qase.Csharp.Commons;
using Qase.Csharp.Commons.Config;
using Qase.Csharp.Commons.Models.Domain;
using Qase.Csharp.Commons.Reporters;
using Qase.Csharp.Commons.Utils;

namespace Qase.MSTest.Reporter
{
    /// <summary>
    /// Main Qase TMS integration point for MSTest via the Microsoft Testing Platform (MTP v2).
    /// Implements <see cref="IDataConsumer"/> to receive test result messages and
    /// <see cref="ITestSessionLifetimeHandler"/> to hook into session start/finish lifecycle.
    ///
    /// Lifecycle flow:
    /// 1. Constructor loads QaseConfig to determine if reporting is enabled.
    /// 2. IsEnabledAsync returns false when Mode is Off, disabling the extension entirely.
    /// 3. OnTestSessionStartingAsync obtains the CoreReporter singleton and starts the test run.
    /// 4. OnTestSessionFinishingAsync uploads results and completes the test run.
    /// </summary>
    public class QaseMSTestExtension : IDataConsumer, ITestSessionLifetimeHandler
    {
        private ICoreReporter? _reporter;
        private readonly QaseConfig _config;
        private readonly ITestResultBuilder _builder = new TestResultBuilder();

        /// <summary>
        /// Initializes a new instance of QaseMSTestExtension.
        /// Loads configuration eagerly so IsEnabledAsync can check Mode synchronously.
        /// </summary>
        public QaseMSTestExtension()
        {
            _config = ConfigFactory.LoadConfig();
        }

        /// <inheritdoc />
        public string Uid => "qase-mstest-reporter";

        /// <inheritdoc />
        public string Version { get; } = typeof(QaseMSTestExtension).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

        /// <inheritdoc />
        public string DisplayName => "Qase MSTest Reporter";

        /// <inheritdoc />
        public string Description => "MSTest integration with Qase TMS";

        /// <inheritdoc />
        public Type[] DataTypesConsumed => new[] { typeof(TestNodeUpdateMessage) };

        /// <inheritdoc />
        public Task<bool> IsEnabledAsync()
        {
            return Task.FromResult(_config.Mode != Mode.Off);
        }

        /// <inheritdoc />
        public async Task ConsumeAsync(IDataProducer dataProducer, IData value, CancellationToken cancellationToken)
        {
            try
            {
                if (value is not TestNodeUpdateMessage testNodeUpdateMessage)
                    return;

                var testNode = testNodeUpdateMessage.TestNode;
                var raw = MapToRawTestData(testNode);
                if (raw == null)
                    return;

                try
                {
                    ApplyOutputAndArtifacts(testNode, raw, _config);
                }
                catch (Exception ex)
                {
                    // The output properties are experimental in MTP; a platform that drops them must
                    // still get its results, only without the logs.
                    Console.Error.WriteLine($"[Qase] Failed to read test output or attachments: {ex.GetType().Name}: {ex.Message}");
                }

                var testResult = _builder.Build(raw);

                if (_reporter != null && !testResult.Ignore)
                {
                    await _reporter.addResult(testResult);
                }
            }
            catch (Exception ex)
            {
                // Catch and log to prevent the testing platform from disabling this extension
                // after an unhandled exception in ConsumeAsync
                Console.Error.WriteLine($"[Qase] ConsumeAsync error: {ex.GetType().Name}: {ex.Message}");
            }
        }

        /// <summary>
        /// Copies the test's output and the files it attached, each only when its option is on.
        /// </summary>
#pragma warning disable TPEXP // StandardOutputProperty and StandardErrorProperty are experimental
        internal static void ApplyOutputAndArtifacts(TestNode testNode, RawTestData raw, QaseConfig config)
        {
            if (!config.CaptureLogs && !config.NativeAttachments)
                return;

            foreach (var property in testNode.Properties.AsEnumerable().ToList())
            {
                switch (property)
                {
                    case StandardOutputProperty output when config.CaptureLogs:
                        raw.StandardOutput = output.StandardOutput;
                        break;
                    case StandardErrorProperty error when config.CaptureLogs:
                        raw.StandardError = error.StandardError;
                        break;
                    case FileArtifactProperty artifact when config.NativeAttachments:
                        var attachment = NativeAttachmentReader.Read(artifact.FileInfo.FullName);
                        if (attachment != null)
                            (raw.NativeAttachments ??= new List<Attachment>()).Add(attachment);
                        break;
                }
            }
        }
#pragma warning restore TPEXP

        /// <summary>
        /// Maps a TestNode to RawTestData, extracting status, timing, error details, and method ID.
        /// Returns null when the node state should not produce a result (in-progress, discovered, etc.).
        /// </summary>
        private static RawTestData? MapToRawTestData(TestNode testNode)
        {
            var stateProperty = testNode.Properties.SingleOrDefault<TestNodeStateProperty>();
            if (stateProperty is null
                or InProgressTestNodeStateProperty
                or DiscoveredTestNodeStateProperty)
            {
                return null;
            }

            TestResultStatus status;
            switch (stateProperty)
            {
                case PassedTestNodeStateProperty:
                    status = TestResultStatus.Passed;
                    break;
                case FailedTestNodeStateProperty:
                    status = TestResultStatus.Failed;
                    break;
                case ErrorTestNodeStateProperty:
                    status = TestResultStatus.Invalid;
                    break;
                case SkippedTestNodeStateProperty:
                    status = TestResultStatus.Skipped;
                    break;
                case TimeoutTestNodeStateProperty:
                    status = TestResultStatus.Failed;
                    break;
                case CancelledTestNodeStateProperty:
                    status = TestResultStatus.Skipped;
                    break;
                default:
                    return null;
            }

            var raw = new RawTestData
            {
                DisplayName = testNode.DisplayName,
                Status = status,
                Thread = Thread.CurrentThread.Name ?? Thread.CurrentThread.ManagedThreadId.ToString()
            };

            // Extract timing from TimingProperty
            var timingProperty = testNode.Properties.SingleOrDefault<TimingProperty>();
            if (timingProperty is not null)
            {
                raw.StartTime = timingProperty.GlobalTiming.StartTime.ToUnixTimeMilliseconds();
                raw.EndTime = timingProperty.GlobalTiming.EndTime.ToUnixTimeMilliseconds();
                raw.Duration = (int)timingProperty.GlobalTiming.Duration.TotalMilliseconds;
            }

            // Extract error details
            switch (stateProperty)
            {
                case FailedTestNodeStateProperty failedState:
                    if (failedState.Exception is not null)
                    {
                        raw.ErrorMessage = failedState.Exception.Message;
                        raw.StackTrace = ExceptionFormatter.FormatStackTrace(failedState.Exception);
                    }
                    else if (failedState.Explanation is not null)
                    {
                        raw.ErrorMessage = failedState.Explanation;
                    }
                    break;
                case ErrorTestNodeStateProperty errorState:
                    if (errorState.Exception is not null)
                    {
                        raw.ErrorMessage = errorState.Exception.Message;
                        raw.StackTrace = ExceptionFormatter.FormatStackTrace(errorState.Exception);
                    }
                    else if (errorState.Explanation is not null)
                    {
                        raw.ErrorMessage = errorState.Explanation;
                    }
                    break;
                case SkippedTestNodeStateProperty skippedState:
                    if (skippedState.Explanation is not null)
                    {
                        raw.ErrorMessage = skippedState.Explanation;
                    }
                    break;
                case TimeoutTestNodeStateProperty timeoutState:
                    raw.ErrorMessage = timeoutState.Explanation ?? timeoutState.Exception?.Message ?? "Test timed out";
                    raw.StackTrace = timeoutState.Exception?.StackTrace;
                    break;
                case CancelledTestNodeStateProperty cancelledState:
                    raw.ErrorMessage = cancelledState.Explanation ?? "Test was cancelled";
                    break;
            }

            // Extract method identification from TestMethodIdentifierProperty (native MTP v2)
            // or VSTestProperty (VSTest bridge fallback)
            var methodIdProperty = testNode.Properties.SingleOrDefault<TestMethodIdentifierProperty>();
            if (methodIdProperty is not null)
            {
                raw.FullTypeName = string.IsNullOrEmpty(methodIdProperty.Namespace)
                    ? methodIdProperty.TypeName
                    : $"{methodIdProperty.Namespace}.{methodIdProperty.TypeName}";
                raw.MethodName = methodIdProperty.MethodName;
                raw.ParameterTypeFullNames = methodIdProperty.ParameterTypeFullNames;
            }
            else
            {
                // Fallback: extract from VSTestProperty (when running through VSTest bridge)
                (raw.FullTypeName, raw.MethodName, raw.ParameterTypeFullNames) = ExtractFromVSTestProperties(testNode);
            }

            if (stateProperty is FailedTestNodeStateProperty { Exception: not null } failed)
            {
                raw.ExceptionTypes = ExtractThrownExceptionType(failed.Exception.Message, raw.MethodName);
            }

            return raw;
        }

        /// <summary>
        /// Extracts method identification from VSTestProperty instances on the TestNode.
        /// Used as fallback when TestMethodIdentifierProperty is not available (VSTest bridge mode).
        /// Reads TestCase.ManagedType and TestCase.ManagedMethod via reflection to avoid
        /// a hard dependency on the Microsoft.Testing.Extensions.VSTestBridge package.
        /// </summary>
        private static (string? fullTypeName, string? methodName, string[]? parameterTypeFullNames) ExtractFromVSTestProperties(TestNode testNode)
        {
            string? managedType = null;
            string? managedMethod = null;

            // Materialize properties into a list to avoid enumerator exhaustion issues
            var allProperties = testNode.Properties.AsEnumerable().ToList();
            foreach (var prop in allProperties)
            {
                var propTypeName = prop.GetType().FullName;
                if (propTypeName != "Microsoft.Testing.Extensions.VSTestBridge.ObjectModel.VSTestProperty")
                    continue;

                var testPropertyObj = prop.GetType().GetProperty("Property")?.GetValue(prop);
                var testCaseObj = prop.GetType().GetProperty("TestCase")?.GetValue(prop);
                if (testPropertyObj is null || testCaseObj is null)
                    continue;

                var id = testPropertyObj.GetType().GetProperty("Id")?.GetValue(testPropertyObj) as string;
                if (id is null) continue;

                if (id != "TestCase.ManagedType" && id != "TestCase.ManagedMethod")
                    continue;

                // Call TestCase.GetPropertyValue(TestProperty) to retrieve the value
                var getValueMethod = testCaseObj.GetType().GetMethod(
                    "GetPropertyValue",
                    BindingFlags.Public | BindingFlags.Instance,
                    null,
                    new[] { testPropertyObj.GetType() },
                    null);
                var val = getValueMethod?.Invoke(testCaseObj, new[] { testPropertyObj }) as string;

                switch (id)
                {
                    case "TestCase.ManagedType":
                        managedType = val;
                        break;
                    case "TestCase.ManagedMethod":
                        managedMethod = val;
                        break;
                }

                if (managedType is not null && managedMethod is not null) break;
            }

            if (managedType is null || managedMethod is null)
                return (null, null, null);

            // Parse ManagedMethod: "MethodName(System.String,System.Int32)" or "MethodName"
            string methodName;
            string[]? parameterTypeFullNames;
            var parenIdx = managedMethod.IndexOf('(');
            if (parenIdx > 0 && managedMethod.EndsWith(")"))
            {
                methodName = managedMethod.Substring(0, parenIdx);
                var paramStr = managedMethod.Substring(parenIdx + 1, managedMethod.Length - parenIdx - 2);
                parameterTypeFullNames = string.IsNullOrEmpty(paramStr)
                    ? null
                    : SplitParameterTypes(paramStr);
            }
            else
            {
                methodName = managedMethod;
                parameterTypeFullNames = null;
            }

            return (managedType, methodName, parameterTypeFullNames);
        }

        /// <summary>
        /// Splits "System.Int32,System.Collections.Generic.List`1[System.String]" on top-level
        /// commas only: a generic argument list has commas of its own.
        /// </summary>
        internal static string[] SplitParameterTypes(string parameterList)
        {
            var result = new System.Collections.Generic.List<string>();
            var depth = 0;
            var start = 0;
            for (var i = 0; i < parameterList.Length; i++)
            {
                switch (parameterList[i])
                {
                    case '[':
                    case '<':
                        depth++;
                        break;
                    case ']':
                    case '>':
                        depth--;
                        break;
                    case ',' when depth == 0:
                        result.Add(parameterList.Substring(start, i - start).Trim());
                        start = i + 1;
                        break;
                }
            }

            result.Add(parameterList.Substring(start).Trim());
            return result.ToArray();
        }

        // "Test method X threw exception:" + newline + "System.InvalidOperationException: boom".
        private static readonly Regex ThrownExceptionLine = new Regex(
            @"^(?<type>[A-Za-z_][\w`+]*(?:\.[A-Za-z_][\w`+]*)+)(?::|\s+--->|\s*$)",
            RegexOptions.CultureInvariant);

        /// <summary>
        /// Recovers the type of an exception the test method threw from MSTest's failure message.
        /// Returns null for an assertion failure, whose message names no type.
        /// </summary>
        internal static string[]? ExtractThrownExceptionType(string? message, string? methodName)
        {
            // On MTP every failure arrives wrapped in MSTestTestNodeException, so the type survives
            // only in the message. Its first line is localized: rely only on the method name it
            // carries and its trailing colon, which keep an assertion's own text from matching.
            if (string.IsNullOrEmpty(message) || string.IsNullOrEmpty(methodName))
            {
                return null;
            }

            var lines = message!.Split('\n');
            if (lines.Length < 2 ||
                lines[0].IndexOf("." + methodName, StringComparison.Ordinal) < 0 ||
                !lines[0].TrimEnd().EndsWith(":", StringComparison.Ordinal))
            {
                return null;
            }

            var match = ThrownExceptionLine.Match(lines[1].Trim());
            return match.Success ? new[] { match.Groups["type"].Value } : null;
        }

        /// <inheritdoc />
        public async Task OnTestSessionStartingAsync(ITestSessionContext testSessionContext)
        {
            // Qase failures must not fail the user's test session.
            try
            {
                _reporter = CoreReporterFactory.GetInstance();
                await _reporter.startTestRun();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[Qase] Failed to start test run: {ex.GetType().Name}: {ex.Message}");
            }
        }

        /// <inheritdoc />
        public async Task OnTestSessionFinishingAsync(ITestSessionContext testSessionContext)
        {
            if (_reporter == null)
                return;

            try
            {
                await _reporter.uploadResults();
                await _reporter.completeTestRun();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[Qase] Failed to complete test run: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}
