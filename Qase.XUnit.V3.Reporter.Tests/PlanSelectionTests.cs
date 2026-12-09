extern alias xunitv3;

using System.Reflection;
using Qase.Csharp.Commons.Attributes;
using Xunit.Sdk;
using xunitv3::Xunit.v3;

namespace Qase.XUnit.V3.Reporter.Tests
{
    public class PlanSelectionTests
    {
        private static readonly IReadOnlyCollection<long> Plan = new HashSet<long> { 102, 501 };

        private static ITestCase TestCase(string methodName)
        {
            var method = typeof(PlanSample).GetMethod(methodName)!;
            var testMethod = new Mock<IXunitTestMethod>();
            testMethod.Setup(m => m.Method).Returns(method);
            var testCase = new Mock<xunitv3::Xunit.v3.IXunitTestCase>();
            testCase.Setup(t => t.TestMethod).Returns(testMethod.Object);
            testCase.Setup(t => t.TestCaseDisplayName).Returns(methodName);
            return testCase.Object;
        }

        private static readonly ITestCase[] AllCases =
        {
            TestCase(nameof(PlanSample.InPlan)),
            TestCase(nameof(PlanSample.NotInPlan)),
            TestCase(nameof(PlanSample.WithoutId)),
            TestCase(nameof(PlanSample.ReqnrollScenario))
        };

        private sealed class FakeDiscoverer : ITestFrameworkDiscoverer
        {
            public ITestAssembly TestAssembly => null!;

            public async ValueTask Find(Func<ITestCase, ValueTask<bool>> callback, ITestFrameworkDiscoveryOptions discoveryOptions,
                Type[]? types = null, CancellationToken? cancellationToken = null)
            {
                foreach (var testCase in AllCases)
                    if (!await callback(testCase))
                        return;
            }
        }

        private sealed class FakeExecutor : ITestFrameworkExecutor
        {
            public List<string> Ran { get; } = new();

            public ValueTask RunTestCases(IReadOnlyCollection<ITestCase> testCases, IMessageSink executionMessageSink,
                ITestFrameworkExecutionOptions executionOptions, CancellationToken? cancellationToken = null)
            {
                Ran.AddRange(testCases.Select(t => t.TestCaseDisplayName));
                return default;
            }
        }

        private static async Task<List<string>> Discover(IReadOnlyCollection<long>? plan)
        {
            var found = new List<string>();
            var discoverer = new QaseTestFramework.PlanFilteringDiscoverer(new FakeDiscoverer(), () => plan);
            await discoverer.Find(t => { found.Add(t.TestCaseDisplayName); return new ValueTask<bool>(true); }, null!);
            return found;
        }

        [Fact]
        public async Task Discovery_WithPlan_ReportsOnlyPlannedTests()
        {
            (await Discover(Plan)).Should().Equal(nameof(PlanSample.InPlan), nameof(PlanSample.ReqnrollScenario));
        }

        [Fact]
        public async Task Discovery_WithoutPlan_ReportsEveryTest()
        {
            (await Discover(null)).Should().HaveCount(AllCases.Length);
        }

        [Fact]
        public async Task Execution_WithPlan_RunsOnlyPlannedTests()
        {
            var inner = new FakeExecutor();
            var executor = new QaseTestFramework.PlanFilteringExecutor(inner, () => Plan);

            await executor.RunTestCases(AllCases, null!, null!);

            inner.Ran.Should().Equal(nameof(PlanSample.InPlan), nameof(PlanSample.ReqnrollScenario));
        }

        [Fact]
        public void Framework_IsTheDefaultXunitFramework()
        {
            typeof(QaseTestFramework).Should().BeDerivedFrom<xunitv3::Xunit.v3.XunitTestFramework>();
        }
    }

    public class PlanSample
    {
        [QaseIds(102)]
        public void InPlan() { }

        [QaseIds(101)]
        public void NotInPlan() { }

        public void WithoutId() { }

        [Trait("Category", "QaseId:501")]
        public void ReqnrollScenario() { }
    }
}
