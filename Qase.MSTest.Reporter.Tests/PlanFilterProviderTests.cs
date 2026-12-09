#pragma warning disable TPEXP // test execution filter providers are experimental in MTP

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Testing.Platform.Requests;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Qase.Csharp.Commons.Attributes;
using Xunit;

namespace Qase.MSTest.Reporter.Tests
{
    public class PlanFilterProviderTests
    {
        private static readonly IReadOnlyCollection<long> Plan = new HashSet<long> { 102, 501 };
        private static readonly Assembly Samples = typeof(PlanSamples.PlannedTests).Assembly;

        private static ITestExecutionFilterProvider Provider(IReadOnlyCollection<long>? plan) =>
            (ITestExecutionFilterProvider)PlanFilterProxy.Create(typeof(ITestExecutionFilterProvider),
                new QasePlanFilterProvider.Selector(() => plan, () => Samples));

        private static Task<ITestExecutionFilter?> GetFilter(IReadOnlyCollection<long>? plan, TestExecutionRequestOrigin origin) =>
            Provider(plan).GetFilterAsync(new TestExecutionFilterContext(TestExecutionRequestKind.Run, origin), CancellationToken.None);

        [Fact]
        public void SelectTestNames_ReturnsOnlyTestMethodsLinkedToPlanCases()
        {
            var names = QasePlanFilterProvider.SelectTestNames(Samples, Plan).ToList();

            names.Should().Contain(new[]
            {
                "Qase.MSTest.Reporter.Tests.PlanSamples.PlannedTests.InPlan",
                "Qase.MSTest.Reporter.Tests.PlanSamples.PlannedTests.OneOfSeveralIdsInPlan",
                "Qase.MSTest.Reporter.Tests.PlanSamples.ReqnrollFeature.ScenarioTaggedWithPlanCase"
            });
            names.Should().NotContain(n => n.EndsWith(".NotInPlan") || n.EndsWith(".WithoutId") || n.EndsWith(".HelperInPlan"));
        }

        [Fact]
        public async Task GetFilterAsync_WithPlan_ReturnsTheSelectedTestNames()
        {
            var filter = await GetFilter(Plan, TestExecutionRequestOrigin.Console);

            filter.Should().BeOfType<TestNodeUidListFilter>()
                .Which.TestNodeUids.Select(u => u.Value)
                .Should().Contain("Qase.MSTest.Reporter.Tests.PlanSamples.PlannedTests.InPlan");
        }

        [Fact]
        public async Task GetFilterAsync_PlanWithoutMatchingTests_SelectsNothing()
        {
            var filter = await GetFilter(new HashSet<long> { 999999 }, TestExecutionRequestOrigin.Console);

            filter.Should().BeOfType<TestNodeUidListFilter>().Which.TestNodeUids.Should().BeEmpty();
        }

        [Fact]
        public async Task GetFilterAsync_WithoutPlan_DoesNotConstrain()
        {
            (await GetFilter(null, TestExecutionRequestOrigin.Console)).Should().BeNull();
        }

        [Fact]
        public async Task GetFilterAsync_IdeRequest_DoesNotConstrain()
        {
            (await GetFilter(Plan, TestExecutionRequestOrigin.Server)).Should().BeNull();
        }

        [Fact]
        public async Task Provider_IdentifiesItselfAndIsEnabled()
        {
            var provider = Provider(Plan);

            provider.Uid.Should().Be("qase-mstest-plan-filter");
            provider.DisplayName.Should().NotBeNullOrEmpty();
            (await provider.IsEnabledAsync()).Should().BeTrue();
        }
    }
}

namespace Qase.MSTest.Reporter.Tests.PlanSamples
{
    [TestClass]
    public class PlannedTests
    {
        [TestMethod, QaseIds(102)]
        public void InPlan() { }

        [TestMethod, QaseIds(101, 501)]
        public void OneOfSeveralIdsInPlan() { }

        [TestMethod, QaseIds(101)]
        public void NotInPlan() { }

        [TestMethod]
        public void WithoutId() { }

        [QaseIds(102)]
        public void HelperInPlan() { }
    }

    [TestClass, TestCategory("feature")]
    public class ReqnrollFeature
    {
        [TestMethod, TestCategory("QaseId:501")]
        public void ScenarioTaggedWithPlanCase() { }
    }
}
