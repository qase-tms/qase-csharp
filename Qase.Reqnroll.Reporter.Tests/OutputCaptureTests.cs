using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Qase.Csharp.Commons.Models.Domain;
using Qase.Reqnroll.Reporter;
using Xunit;

namespace Qase.Reqnroll.Reporter.Tests;

public class OutputCaptureTests
{
    // A scenario the bindings track carries the "QaseSteps" key.
    private static Dictionary<string, object> TrackedScenario() => new() { ["QaseSteps"] = new List<StepResult>() };

    [Fact]
    public void OnOutputAdded_WhenOn_CollectsLinesInOrder()
    {
        var scenario = TrackedScenario();

        QaseReqnrollBindings.OnOutputAdded(scenario, "first", captureLogs: true);
        QaseReqnrollBindings.OnOutputAdded(scenario, "second", captureLogs: true);

        scenario["QaseOutput"].ToString().Should().Be("first" + System.Environment.NewLine + "second" + System.Environment.NewLine);
    }

    [Fact]
    public void OnOutputAdded_WhenOff_CollectsNothing()
    {
        var scenario = TrackedScenario();

        QaseReqnrollBindings.OnOutputAdded(scenario, "line", captureLogs: false);

        scenario.Should().NotContainKey("QaseOutput");
    }

    [Fact]
    public void OnOutputAdded_ForUntrackedScenario_CollectsNothing()
    {
        var scenario = new Dictionary<string, object>();

        QaseReqnrollBindings.OnOutputAdded(scenario, "line", captureLogs: true);
        QaseReqnrollBindings.OnOutputAdded(null, "line", captureLogs: true);

        scenario.Should().BeEmpty();
    }

    [Fact]
    public void OnAttachmentAdded_WhenOn_ReadsFile()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".txt");
        File.WriteAllText(path, "native");
        var scenario = TrackedScenario();

        QaseReqnrollBindings.OnAttachmentAdded(scenario, path, nativeAttachments: true);
        File.Delete(path);

        var attachments = (List<Attachment>)scenario["QaseNativeAttachments"];
        attachments.Should().ContainSingle().Which.FileName.Should().Be(Path.GetFileName(path));
    }

    [Fact]
    public void OnAttachmentAdded_WhenOff_ReadsNothing()
    {
        var scenario = TrackedScenario();

        QaseReqnrollBindings.OnAttachmentAdded(scenario, "/tmp/whatever.txt", nativeAttachments: false);

        scenario.Should().NotContainKey("QaseNativeAttachments");
    }
}
