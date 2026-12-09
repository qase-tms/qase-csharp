#pragma warning disable TPEXP // StandardOutputProperty and StandardErrorProperty are experimental

using System;
using System.IO;
using FluentAssertions;
using Microsoft.Testing.Platform.Extensions.Messages;
using Qase.Csharp.Commons.Config;
using Qase.Csharp.Commons.Models.Domain;
using Qase.XUnit.V3.Reporter;
using Xunit;

namespace Qase.XUnit.V3.Reporter.Tests
{
    public class OutputAndArtifactsTests : IDisposable
    {
        private readonly string _artifactPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".txt");

        public OutputAndArtifactsTests()
        {
            File.WriteAllText(_artifactPath, "native");
        }

        public void Dispose()
        {
            File.Delete(_artifactPath);
        }

        private TestNode CreateNode() => new TestNode
        {
            Uid = new TestNodeUid("id"),
            DisplayName = "Probe",
            Properties = new PropertyBag(
                new StandardOutputProperty("out line"),
                new StandardErrorProperty("err line"),
                new FileArtifactProperty(new FileInfo(_artifactPath), "artifact"),
                PassedTestNodeStateProperty.CachedInstance)
        };

        [Fact]
        public void Apply_WithOptionsOn_CopiesOutputAndReadsArtifact()
        {
            var raw = new RawTestData();

            QaseXUnitV3Extension.ApplyOutputAndArtifacts(CreateNode(), raw, new QaseConfig { CaptureLogs = true, NativeAttachments = true });

            raw.StandardOutput.Should().Be("out line");
            raw.StandardError.Should().Be("err line");
            var attachment = raw.NativeAttachments.Should().ContainSingle().Subject;
            attachment.FileName.Should().Be(Path.GetFileName(_artifactPath));
            attachment.ContentBytes.Should().Equal(System.Text.Encoding.UTF8.GetBytes("native"));
        }

        [Fact]
        public void Apply_WithOptionsOff_LeavesRawUntouched()
        {
            var raw = new RawTestData();

            QaseXUnitV3Extension.ApplyOutputAndArtifacts(CreateNode(), raw, new QaseConfig());

            raw.StandardOutput.Should().BeNull();
            raw.StandardError.Should().BeNull();
            raw.NativeAttachments.Should().BeNull();
        }

        [Fact]
        public void Apply_WithOnlyNativeAttachments_SkipsOutput()
        {
            var raw = new RawTestData();

            QaseXUnitV3Extension.ApplyOutputAndArtifacts(CreateNode(), raw, new QaseConfig { NativeAttachments = true });

            raw.StandardOutput.Should().BeNull();
            raw.NativeAttachments.Should().ContainSingle();
        }

        [Fact]
        public void Apply_ArtifactDeletedBeforeRead_IsSkipped()
        {
            File.Delete(_artifactPath);
            var raw = new RawTestData();

            QaseXUnitV3Extension.ApplyOutputAndArtifacts(CreateNode(), raw, new QaseConfig { NativeAttachments = true });

            raw.NativeAttachments.Should().BeNull();
        }
    }
}
