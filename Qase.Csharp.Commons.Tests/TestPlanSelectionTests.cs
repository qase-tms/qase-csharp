using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Qase.Csharp.Commons.Config;
using Qase.Csharp.Commons.Utils;
using Xunit;

namespace Qase.Csharp.Commons.Tests
{
    [Collection("TestPlanSelection")]
    public class TestPlanSelectionTests : IDisposable
    {
        private readonly Func<QaseConfig, Task<List<long>>> _originalLoader = TestPlanSelection.Loader;

        public void Dispose()
        {
            TestPlanSelection.Loader = _originalLoader;
            TestPlanSelection.Reset();
        }

        private static QaseConfig Config(Mode mode, long? planId)
        {
            var config = new QaseConfig { Mode = mode };
            config.TestOps.Plan.Id = planId;
            return config;
        }

        [Theory]
        [InlineData(Mode.TestOps, null)]
        [InlineData(Mode.TestOps, 0L)]
        [InlineData(Mode.Report, 3L)]
        [InlineData(Mode.Off, 3L)]
        public void Load_WithoutPlanOrOutsideTestOps_RunsEverythingWithoutCallingQase(Mode mode, long? planId)
        {
            var called = false;
            TestPlanSelection.Loader = _ => { called = true; return Task.FromResult(new List<long> { 1 }); };

            TestPlanSelection.Load(Config(mode, planId)).Should().BeNull();
            called.Should().BeFalse();
        }

        [Fact]
        public void Load_WithPlan_ReturnsItsCaseIds()
        {
            TestPlanSelection.Loader = _ => Task.FromResult(new List<long> { 102, 501 });

            TestPlanSelection.Load(Config(Mode.TestOps, 3)).Should().BeEquivalentTo(new[] { 102L, 501L });
        }

        [Fact]
        public void Load_EmptyPlan_RunsEverything()
        {
            TestPlanSelection.Loader = _ => Task.FromResult(new List<long>());

            TestPlanSelection.Load(Config(Mode.TestOps, 3)).Should().BeNull();
        }

        [Fact]
        public void Load_ApiFailure_RunsEverything()
        {
            TestPlanSelection.Loader = _ => throw new InvalidOperationException("Unauthorized");

            TestPlanSelection.Load(Config(Mode.TestOps, 3)).Should().BeNull();
        }

        [Fact]
        public void IsSelected_MatchesAnyIdOfTheTest()
        {
            var plan = new HashSet<long> { 102, 501 };

            TestPlanSelection.IsSelected(new long[] { 101, 102 }, plan).Should().BeTrue();
            TestPlanSelection.IsSelected(new long[] { 101 }, plan).Should().BeFalse();
            TestPlanSelection.IsSelected(new long[0], plan).Should().BeFalse();
            TestPlanSelection.IsSelected(null, plan).Should().BeFalse();
        }

        [Fact]
        public void ParseTagIds_ReadsReqnrollQaseIdTags()
        {
            var ids = TestPlanSelection.ParseTagIds(new[] { "smoke", "QaseId:12", "qaseid:13, 14", "QaseId:x" });

            ids.Should().Equal(12L, 13L, 14L);
        }

        [Fact]
        public void GetLinkedCaseIds_ReadsQaseIdsAndCategoryTagsOfMethodAndClass()
        {
            var method = typeof(LinkedSample).GetMethod(nameof(LinkedSample.Scenario))!;

            TestPlanSelection.GetLinkedCaseIds(method).Should().BeEquivalentTo(new[] { 1L, 2L, 3L });
        }

        [AttributeUsage(AttributeTargets.All, AllowMultiple = true)]
        private sealed class CategorySampleAttribute : Attribute
        {
            public CategorySampleAttribute(string name, string value) { }
        }

        [CategorySample("Category", "QaseId:3")]
        private sealed class LinkedSample
        {
            [Qase.Csharp.Commons.Attributes.QaseIds(1)]
            [CategorySample("Category", "QaseId:2")]
            [CategorySample("Category", "smoke")]
            public void Scenario() { }
        }
    }
}
