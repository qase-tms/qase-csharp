using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Testing.Platform.Extensions;
using Microsoft.Testing.Platform.Extensions.Messages;
using Microsoft.Testing.Platform.Extensions.TestHost;
using Microsoft.Testing.Platform.Services;
using Qase.Csharp.Commons;
using Qase.Csharp.Commons.Config;
using Qase.Csharp.Commons.Models.Domain;
using Qase.Csharp.Commons.Reporters;
using Qase.Csharp.Commons.Utils;

namespace Qase.XUnit.V3.Reporter
{
    /// <summary>
    /// Main Qase TMS integration point for xUnit v3 via the Microsoft Testing Platform (MTP v2).
    /// Implements <see cref="IDataConsumer"/> to receive test result messages and
    /// <see cref="ITestSessionLifetimeHandler"/> to hook into session start/finish lifecycle.
    ///
    /// Lifecycle flow:
    /// 1. Constructor loads QaseConfig to determine if reporting is enabled.
    /// 2. IsEnabledAsync returns false when Mode is Off, disabling the extension entirely.
    /// 3. OnTestSessionStartingAsync obtains the CoreReporter singleton and starts the test run.
    /// 4. OnTestSessionFinishingAsync uploads results and completes the test run.
    ///
    /// Key difference from MSTest reporter: xUnit v3 natively populates TestMethodIdentifierProperty
    /// on TestNode when running via MTP -- no VSTest bridge fallback is needed.
    /// </summary>
    public class QaseXUnitV3Extension : IDataConsumer, ITestSessionLifetimeHandler
    {
        private ICoreReporter? _reporter;
        private readonly QaseConfig _config;
        private readonly ITestResultBuilder _builder = new TestResultBuilder();

        /// <summary>
        /// Initializes a new instance of QaseXUnitV3Extension.
        /// Loads configuration eagerly so IsEnabledAsync can check Mode synchronously.
        /// </summary>
        public QaseXUnitV3Extension()
        {
            _config = ConfigFactory.LoadConfig();
        }

        /// <inheritdoc />
        public string Uid => "qase-xunit-v3-reporter";

        /// <inheritdoc />
        public string Version { get; } = typeof(QaseXUnitV3Extension).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

        /// <inheritdoc />
        public string DisplayName => "Qase xUnit v3 Reporter";

        /// <inheritdoc />
        public string Description => "xUnit v3 integration with Qase TMS";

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

                        // xUnit reports every exception that is not its own assertion as an error, third-party
                        // assertions (Shouldly, Moq) included; hand the thrown type to the classifier instead.
                        var thrownType = ExtractThrownExceptionType(errorState.Exception.Message);
                        if (thrownType is not null)
                        {
                            raw.Status = TestResultStatus.Failed;
                            raw.ExceptionTypes = thrownType;
                        }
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

            // Extract method identification from TestMethodIdentifierProperty (native MTP v2).
            // xUnit v3 natively populates this property -- no VSTest bridge fallback needed.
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
                Console.Error.WriteLine(
                    $"[Qase] TestMethodIdentifierProperty not found for test: {testNode.DisplayName}");
            }

            return raw;
        }

        // xUnit's MTP adapter wraps the exception and writes its type first: "System.InvalidOperationException : boom".
        private static readonly Regex ThrownExceptionLine = new Regex(
            @"^(?<type>[A-Za-z_][\w`+]*(?:\.[A-Za-z_][\w`+]*)+) :",
            RegexOptions.CultureInvariant);

        /// <summary>
        /// Recovers the type of the exception the test threw from the message xUnit reports for an errored test.
        /// </summary>
        internal static string[]? ExtractThrownExceptionType(string? message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return null;
            }

            var match = ThrownExceptionLine.Match(message);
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
