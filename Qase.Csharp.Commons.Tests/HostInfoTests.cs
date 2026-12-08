using System;
using System.Reflection;
using FluentAssertions;
using Qase.Csharp.Commons.Core;
using Xunit;

namespace Qase.Csharp.Commons.Tests
{
    public class HostInfoTests
    {
        [Theory]
        [InlineData("qase.xunit.reporters", "qase-xunit")]
        [InlineData("Qase.XUnit.V3.Reporter", "qase-xunitv3")]
        [InlineData("Qase.NUnit.Reporter", "qase-nunit")]
        [InlineData("Qase.MSTest.Reporter", "qase-mstest")]
        [InlineData("Qase.ReqnrollPlugin", "qase-reqnroll")]
        public void DetectReporter_ShouldRecognizeShippedAssemblyName(string assemblyName, string expectedReporter)
        {
            var loaded = new[]
            {
                new AssemblyName("xunit.core") { Version = new Version(2, 9, 0) },
                new AssemblyName(assemblyName) { Version = new Version(2, 1, 1) },
            };

            var (reporter, version) = HostInfo.DetectReporter(loaded);

            reporter.Should().Be(expectedReporter);
            version.Should().Be("2.1.1");
        }

        [Fact]
        public void DetectReporter_ShouldReturnNull_WhenNoReporterLoaded()
        {
            var (reporter, version) = HostInfo.DetectReporter(new[] { new AssemblyName("xunit.core") });

            reporter.Should().BeNull();
            version.Should().BeNull();
        }
    }
}
