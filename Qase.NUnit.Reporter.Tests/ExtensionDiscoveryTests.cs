using System.Linq;
using FluentAssertions;
using NUnit.Engine;
using Xunit;

namespace Qase.NUnit.Reporter.Tests
{
    /// <summary>
    /// Runs the extension discovery of the NUnit engine bundled with NUnit3TestAdapter 6.x
    /// against this project's output folder, where the engine sits next to the reporter
    /// exactly as it does in a user's test project.
    /// </summary>
    public class ExtensionDiscoveryTests
    {
        [Fact]
        public void Engine_FindsQaseListener_InTestOutputFolder()
        {
            using var engine = new TestEngine();
            engine.Initialize();

            var extensionService = engine.Services.GetService<IExtensionService>();
            var listeners = extensionService
                .GetExtensionNodes("/NUnit/Engine/TypeExtensions/ITestEventListener")
                .Select(node => node.TypeName);

            listeners.Should().Contain(typeof(QaseNUnitEventListener).FullName);
        }
    }
}
