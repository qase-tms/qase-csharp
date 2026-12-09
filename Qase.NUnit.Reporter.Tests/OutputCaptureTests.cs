using System;
using System.IO;
using System.Reflection;
using FluentAssertions;
using Moq;
using Qase.Csharp.Commons.Models.Domain;
using Qase.Csharp.Commons.Reporters;
using Qase.Csharp.Commons.Utils;
using Qase.NUnit.Reporter;
using Xunit;

namespace Qase.NUnit.Reporter.Tests
{
    /// <summary>
    /// Drives the listener with the XML NUnit sends for a test that writes to the console
    /// and calls TestContext.AddTestAttachment.
    /// </summary>
    [Collection("Listener")]
    public class OutputCaptureTests : IDisposable
    {
        private readonly QaseNUnitEventListener _listener = new();
        private readonly Mock<ICoreReporter> _reporter = new();
        private readonly string _attachmentPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".txt");
        private RawTestData? _captured;

        public OutputCaptureTests()
        {
            File.WriteAllText(_attachmentPath, "native");
            Environment.SetEnvironmentVariable("QASE_MODE", "report");
            SetStatic("_reporter", _reporter.Object);

            var builder = new Mock<ITestResultBuilder>();
            builder.Setup(b => b.Build(It.IsAny<RawTestData>()))
                .Callback<RawTestData>(raw => _captured = raw)
                .Returns(new TestResult { Execution = new TestResultExecution { Status = TestResultStatus.Passed } });
            SetStatic("_builder", builder.Object);
        }

        public void Dispose()
        {
            SetStatic("_reporter", null);
            SetStatic("_builder", new TestResultBuilder());
            Environment.SetEnvironmentVariable("QASE_MODE", null);
            Environment.SetEnvironmentVariable("QASE_CAPTURE_LOGS", null);
            Environment.SetEnvironmentVariable("QASE_NATIVE_ATTACHMENTS", null);
            ResetFactory();
            File.Delete(_attachmentPath);
        }

        [Fact]
        public void TestCase_WithOptionsOn_PassesOutputAndAttachments()
        {
            Configure(captureLogs: true, nativeAttachments: true);

            RunTest();

            _captured!.StandardOutput.Should().Be("out line\n");
            _captured.StandardError.Should().Be("err line\n");
            _captured.NativeAttachments.Should().ContainSingle()
                .Which.FileName.Should().Be(Path.GetFileName(_attachmentPath));
        }

        [Fact]
        public void TestCase_WithOptionsOff_PassesNeither()
        {
            Configure(captureLogs: false, nativeAttachments: false);

            RunTest();

            _captured!.StandardOutput.Should().BeNull();
            _captured.StandardError.Should().BeNull();
            _captured.NativeAttachments.Should().BeNull();
        }

        [Fact]
        public void TestCase_DoesNotTakeStderrOfAnotherTest()
        {
            Configure(captureLogs: true, nativeAttachments: false);
            _listener.OnTestEvent(@"<test-output stream=""Error"" testid=""0-2""><![CDATA[other test]]></test-output>");

            RunTest();

            _captured!.StandardError.Should().Be("err line\n");
        }

        private void RunTest()
        {
            _listener.OnTestEvent(@"<start-test id=""0-1"" name=""Probe"" fullname=""Ns.C.Probe"" classname=""Ns.C"" methodname=""Probe"" />");
            _listener.OnTestEvent(@"<test-output stream=""Error"" testid=""0-1""><![CDATA[err line
]]></test-output>");
            _listener.OnTestEvent(@"<test-output stream=""Progress"" testid=""0-1""><![CDATA[progress line
]]></test-output>");
            _listener.OnTestEvent($@"<test-case id=""0-1"" name=""Probe"" fullname=""Ns.C.Probe"" classname=""Ns.C"" methodname=""Probe"" result=""Passed"">
  <output><![CDATA[out line
]]></output>
  <attachments><attachment><filePath>{_attachmentPath}</filePath><description><![CDATA[d]]></description></attachment></attachments>
</test-case>");
        }

        private static void Configure(bool captureLogs, bool nativeAttachments)
        {
            Environment.SetEnvironmentVariable("QASE_CAPTURE_LOGS", captureLogs ? "true" : "false");
            Environment.SetEnvironmentVariable("QASE_NATIVE_ATTACHMENTS", nativeAttachments ? "true" : "false");
            ResetFactory();
        }

        private static void SetStatic(string field, object? value)
        {
            typeof(QaseNUnitEventListener)
                .GetField(field, BindingFlags.NonPublic | BindingFlags.Static)!
                .SetValue(null, value);
        }

        private static void ResetFactory()
        {
            typeof(CoreReporterFactory)
                .GetMethod("Reset", BindingFlags.NonPublic | BindingFlags.Static)!
                .Invoke(null, null);
        }
    }
}
