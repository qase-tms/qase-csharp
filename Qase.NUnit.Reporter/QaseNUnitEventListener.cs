using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using NUnit.Engine;
using NUnit.Engine.Extensibility;
using Qase.Csharp.Commons;
using Qase.Csharp.Commons.Models.Domain;
using Qase.Csharp.Commons.Reporters;
using Qase.Csharp.Commons.Utils;

namespace Qase.NUnit.Reporter
{
    /// <summary>
    /// NUnit Event Listener for Qase TMS integration
    /// </summary>
    [Extension(Description = "Qase NUnit Event Listener", EngineVersion = "3.4")]
    public class QaseNUnitEventListener : ITestEventListener
    {
        private static readonly object _lockObject = new object();
        private static string? _logFilePath;
        private static ICoreReporter? _reporter;
        private static ITestResultBuilder _builder = new TestResultBuilder();
        private static readonly ConcurrentDictionary<string, RawTestData> _rawTestData = new();
        // NUnit keeps stdout in the test-case <output>, but sends stderr only as separate test-output events.
        private static readonly ConcurrentDictionary<string, StringBuilder> _standardError = new();

        private static string LogFilePath
        {
            get
            {
                if (_logFilePath == null)
                {
                    var logDirectory = Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "logs"
                    );

                    Directory.CreateDirectory(logDirectory);

                    _logFilePath = Path.Combine(
                        logDirectory,
                        $"qase-nunit-{DateTime.Now:yyyyMMdd-HHmmss}.log"
                    );
                }

                return _logFilePath;
            }
        }

        private static ICoreReporter Reporter
        {
            get
            {
                if (_reporter == null)
                {
                    _reporter = CoreReporterFactory.GetInstance();
                }
                return _reporter;
            }
        }

        private static void WriteToFile(string message)
        {
            // Raw NUnit event dumps are a troubleshooting aid, not something every run should pay for.
            if (!CoreReporterFactory.GetConfig().Debug)
                return;

            try
            {
                lock (_lockObject)
                {
                    var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    var logMessage = $"[{timestamp}] {message}";

                    File.AppendAllText(LogFilePath, logMessage + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                // Fallback to console if file writing fails
                Console.WriteLine($"[Qase] Failed to write to log file: {ex.Message}");
                Console.WriteLine($"[Qase] Original message: {message}");
            }
        }

        // Errors must reach the user even without debug; the file dump only adds detail when debug is on.
        private static void ReportError(string context, Exception ex)
        {
            var message = $"[Qase] {context}: {ex.GetType().Name}: {ex.Message}";
            Console.Error.WriteLine(message);
            WriteToFile(message);
        }

        /// <summary>
        /// Handles test events from NUnit Engine
        /// </summary>
        /// <param name="report">XML-formatted test event report</param>
        public void OnTestEvent(string report)
        {
            // Off mode: no reporter, no log file, no work per event.
            if (!CoreReporterFactory.IsReportingEnabled())
            {
                return;
            }

            try
            {
                // Log the full XML for debugging (formatted for readability)
                WriteToFile($"[Qase] Raw XML Event:");
                try
                {
                    var xmlDocForLogging = new XmlDocument();
                    xmlDocForLogging.LoadXml(report);
                    using (var stringWriter = new StringWriter())
                    {
                        using (var xmlWriter = new System.Xml.XmlTextWriter(stringWriter)
                        {
                            Formatting = System.Xml.Formatting.Indented,
                            Indentation = 2
                        })
                        {
                            xmlDocForLogging.WriteTo(xmlWriter);
                        }
                        WriteToFile(stringWriter.ToString());
                    }
                }
                catch
                {
                    // If formatting fails, just write raw XML
                    WriteToFile(report);
                }
                WriteToFile("---");

                var xmlDoc = new XmlDocument();
                xmlDoc.LoadXml(report);

                // Determine event type by root element name
                var rootElement = xmlDoc.DocumentElement;
                if (rootElement == null)
                    return;

                var eventType = rootElement.Name;

                switch (eventType)
                {
                    case "start-run":
                        HandleStartRun(rootElement);
                        break;

                    case "test-run":
                        HandleTestRun(rootElement);
                        break;

                    case "start-test":
                        HandleStartTest(rootElement);
                        break;

                    case "test-case":
                        HandleTestCase(rootElement);
                        break;

                    case "test-output":
                        HandleTestOutput(rootElement);
                        break;
                }
            }
            catch (Exception ex)
            {
                ReportError("Error processing test event", ex);
                WriteToFile($"[Qase] XML: {report}");
            }
        }

        private void HandleStartRun(XmlElement element)
        {
            var id = element.GetAttribute("id");
            var testCount = element.GetAttribute("testcasecount");
            var startTime = element.GetAttribute("start-time");

            WriteToFile($"[Qase] Test run started - ID: {id}, Tests: {testCount}, Start: {startTime}");

            try
            {
                Reporter.startTestRun().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                ReportError("Failed to start test run", ex);
            }
        }

        private void HandleTestRun(XmlElement element)
        {
            var id = element.GetAttribute("id");
            var result = element.GetAttribute("result");
            var total = element.GetAttribute("total");
            var passed = element.GetAttribute("passed");
            var failed = element.GetAttribute("failed");
            var skipped = element.GetAttribute("skipped");
            var duration = element.GetAttribute("duration");

            WriteToFile($"[Qase] Test run finished - ID: {id}, Result: {result}");
            WriteToFile($"[Qase] Summary - Total: {total}, Passed: {passed}, Failed: {failed}, Skipped: {skipped}, Duration: {duration}s");

            try
            {
                Reporter.uploadResults().GetAwaiter().GetResult();
                Reporter.completeTestRun().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                ReportError("Error completing test run", ex);
            }
        }

        private void HandleStartTest(XmlElement element)
        {
            var id = element.GetAttribute("id");
            var name = element.GetAttribute("name");
            var fullName = element.GetAttribute("fullname");

            WriteToFile($"[Qase] Test started - ID: {id}, Name: {name}, FullName: {fullName}");

            _rawTestData[id] = CreateRawTestData(element);
        }

        /// <summary>
        /// Identifies the test by NUnit's own classname/methodname attributes. Splitting the
        /// fullname breaks on parameterized fixtures ("Ns.Class(1).Method(2)") and on TestName overrides.
        /// </summary>
        private static RawTestData CreateRawTestData(XmlElement element)
        {
            var raw = new RawTestData
            {
                DisplayName = element.GetAttribute("name"),
                Status = TestResultStatus.Skipped,
                Thread = System.Threading.Thread.CurrentThread.Name ??
                    System.Threading.Thread.CurrentThread.ManagedThreadId.ToString()
            };

            var className = element.GetAttribute("classname");
            var methodName = element.GetAttribute("methodname");
            if (!string.IsNullOrEmpty(className) && !string.IsNullOrEmpty(methodName))
            {
                raw.FullTypeName = className;
                raw.MethodName = methodName;
            }
            else
            {
                raw.FullTestName = element.GetAttribute("fullname");
            }

            return raw;
        }

        private void HandleTestCase(XmlElement element)
        {
            var id = element.GetAttribute("id");
            var name = element.GetAttribute("name");
            var fullName = element.GetAttribute("fullname");
            var result = element.GetAttribute("result");
            var duration = element.GetAttribute("duration");
            var startTime = element.GetAttribute("start-time");
            var endTime = element.GetAttribute("end-time");

            WriteToFile($"[Qase] Test case finished - ID: {id}, Name: {name}, FullName: {fullName}");
            WriteToFile($"[Qase]   Result: {result}, Duration: {duration}s, Start: {startTime}, End: {endTime}");

            if (!_rawTestData.TryGetValue(id, out var raw))
            {
                raw = CreateRawTestData(element);
            }

            // Map result status
            raw.Status = MapResultStatus(result);

            // Set timing
            if (DateTimeOffset.TryParse(startTime, out var startOffset))
            {
                raw.StartTime = startOffset.ToUnixTimeMilliseconds();
                WriteToFile($"[Qase] StartTime parsing - raw: '{startTime}', parsed: {startOffset:O}, unix ms: {raw.StartTime}");
            }
            else if (DateTime.TryParse(startTime, out var start))
            {
                raw.StartTime = new DateTimeOffset(start, TimeSpan.Zero).ToUnixTimeMilliseconds();
                WriteToFile($"[Qase] StartTime parsing (fallback) - raw: '{startTime}', parsed: {start:O}, unix ms: {raw.StartTime}");
            }
            else
            {
                WriteToFile($"[Qase] Failed to parse startTime: '{startTime}'");
            }

            if (DateTimeOffset.TryParse(endTime, out var endOffset))
            {
                raw.EndTime = endOffset.ToUnixTimeMilliseconds();
                WriteToFile($"[Qase] EndTime parsing - raw: '{endTime}', parsed: {endOffset:O}, unix ms: {raw.EndTime}");
            }
            else if (DateTime.TryParse(endTime, out var end))
            {
                raw.EndTime = new DateTimeOffset(end, TimeSpan.Zero).ToUnixTimeMilliseconds();
                WriteToFile($"[Qase] EndTime parsing (fallback) - raw: '{endTime}', parsed: {end:O}, unix ms: {raw.EndTime}");
            }
            else
            {
                WriteToFile($"[Qase] Failed to parse endTime: '{endTime}'");
            }

            if (double.TryParse(duration, NumberStyles.Float, CultureInfo.InvariantCulture, out var durationSeconds))
            {
                raw.Duration = (int)Math.Round(durationSeconds * 1000);
                WriteToFile($"[Qase] Duration parsing - raw: '{duration}', parsed seconds: {durationSeconds}, milliseconds: {raw.Duration}");
            }
            else
            {
                WriteToFile($"[Qase] Failed to parse duration: '{duration}'");
            }

            // Extract failure information
            if (result == "Failed")
            {
                var failureNode = element.SelectSingleNode("failure");
                if (failureNode != null)
                {
                    var messageNode = failureNode.SelectSingleNode("message");
                    var stackTraceNode = failureNode.SelectSingleNode("stack-trace");

                    raw.ErrorMessage = messageNode?.InnerText ?? "";
                    raw.StackTrace = stackTraceNode?.InnerText ?? "";

                    var label = element.GetAttribute("label");
                    var assertsAttr = element.GetAttribute("asserts");

                    int? assertsCount = null;
                    if (!string.IsNullOrEmpty(assertsAttr) && int.TryParse(assertsAttr, out var parsedCount))
                    {
                        assertsCount = parsedCount;
                    }

                    WriteToFile($"[Qase] Failure analysis - label: '{label}', asserts: '{assertsAttr}' (parsed: {assertsCount?.ToString() ?? "null"})");

                    raw.FailureLabel = label;
                    raw.AssertsCount = assertsCount;
                }
            }
            else if (result == "Skipped" || result == "Inconclusive")
            {
                var reasonNode = element.SelectSingleNode("reason");
                raw.ErrorMessage = reasonNode?.SelectSingleNode("message")?.InnerText ?? "";
            }

            _standardError.TryRemove(id, out var standardError);
            var config = CoreReporterFactory.GetConfig();
            if (config.CaptureLogs)
            {
                raw.StandardOutput = element.SelectSingleNode("output")?.InnerText;
                raw.StandardError = standardError?.ToString();
            }

            if (config.NativeAttachments)
            {
                raw.NativeAttachments = ReadAttachments(element);
            }

            var testResult = _builder.Build(raw);

            WriteToFile($"[Qase] Final status: {testResult.Execution?.Status}");

            // Send to Qase if not ignored
            if (!testResult.Ignore)
            {
                try
                {
                    Reporter.addResult(testResult).GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    ReportError("Failed to add result", ex);
                }
            }

            _rawTestData.TryRemove(id, out _);
        }

        private static void HandleTestOutput(XmlElement element)
        {
            if (element.GetAttribute("stream") != "Error" || !CoreReporterFactory.GetConfig().CaptureLogs)
                return;

            var testId = element.GetAttribute("testid");
            if (string.IsNullOrEmpty(testId))
                return;

            var builder = _standardError.GetOrAdd(testId, _ => new StringBuilder());
            lock (builder)
            {
                builder.Append(element.InnerText);
            }
        }

        internal static List<Attachment>? ReadAttachments(XmlElement testCase)
        {
            var nodes = testCase.SelectNodes("attachments/attachment/filePath");
            if (nodes == null || nodes.Count == 0)
                return null;

            var attachments = new List<Attachment>();
            foreach (XmlNode node in nodes)
            {
                var attachment = NativeAttachmentReader.Read(node.InnerText.Trim());
                if (attachment != null)
                    attachments.Add(attachment);
            }

            return attachments;
        }

        private static TestResultStatus MapResultStatus(string result)
        {
            return result switch
            {
                "Passed" => TestResultStatus.Passed,
                "Failed" => TestResultStatus.Failed,
                "Skipped" => TestResultStatus.Skipped,
                "Inconclusive" => TestResultStatus.Skipped,
                // Assert.Warn: the test ran to completion and its assertions held.
                "Warning" => TestResultStatus.Passed,
                _ => TestResultStatus.Skipped
            };
        }
    }
}
