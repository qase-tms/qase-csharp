#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Qase.Csharp.Commons.Utils;
using Xunit.Sdk;
using Xunit.v3;

namespace Qase.XUnit.V3.Reporter
{
    /// <summary>
    /// The default xUnit v3 framework, except that with <c>testops.plan.id</c> set it skips tests that are not
    /// linked to a case of the plan. The package registers it through build/Qase.XUnit.V3.Reporter.props;
    /// a project with its own test framework can derive from this class instead.
    /// </summary>
    public class QaseTestFramework : XunitTestFramework
    {
        /// <inheritdoc />
        public QaseTestFramework()
        {
        }

        /// <inheritdoc />
        public QaseTestFramework(string? configFileName) : base(configFileName)
        {
        }

        /// <inheritdoc />
        protected override ITestFrameworkDiscoverer CreateDiscoverer(Assembly assembly) =>
            new PlanFilteringDiscoverer(base.CreateDiscoverer(assembly), TestPlanSelection.GetCaseIds);

        /// <inheritdoc />
        protected override ITestFrameworkExecutor CreateExecutor(Assembly assembly) =>
            new PlanFilteringExecutor(base.CreateExecutor(assembly), TestPlanSelection.GetCaseIds);

        internal static bool IsSelected(ITestCase testCase, IReadOnlyCollection<long>? planCaseIds)
        {
            if (planCaseIds == null)
                return true;

            // Test cases that do not come from a method (none in xUnit itself) are left alone.
            var method = (testCase as IXunitTestCase)?.TestMethod.Method;
            return method == null || TestPlanSelection.IsSelected(TestPlanSelection.GetLinkedCaseIds(method), planCaseIds);
        }

        internal sealed class PlanFilteringDiscoverer : ITestFrameworkDiscoverer
        {
            private readonly ITestFrameworkDiscoverer _inner;
            private readonly Func<IReadOnlyCollection<long>?> _planCaseIds;

            internal PlanFilteringDiscoverer(ITestFrameworkDiscoverer inner, Func<IReadOnlyCollection<long>?> planCaseIds)
            {
                _inner = inner;
                _planCaseIds = planCaseIds;
            }

            public ITestAssembly TestAssembly => _inner.TestAssembly;

            public ValueTask Find(Func<ITestCase, ValueTask<bool>> callback, ITestFrameworkDiscoveryOptions discoveryOptions,
                Type[]? types = null, CancellationToken? cancellationToken = null)
            {
                var planCaseIds = _planCaseIds();
                return _inner.Find(
                    testCase => IsSelected(testCase, planCaseIds) ? callback(testCase) : new ValueTask<bool>(true),
                    discoveryOptions, types, cancellationToken);
            }
        }

        internal sealed class PlanFilteringExecutor : ITestFrameworkExecutor
        {
            private readonly ITestFrameworkExecutor _inner;
            private readonly Func<IReadOnlyCollection<long>?> _planCaseIds;

            internal PlanFilteringExecutor(ITestFrameworkExecutor inner, Func<IReadOnlyCollection<long>?> planCaseIds)
            {
                _inner = inner;
                _planCaseIds = planCaseIds;
            }

            public ValueTask RunTestCases(IReadOnlyCollection<ITestCase> testCases, IMessageSink executionMessageSink,
                ITestFrameworkExecutionOptions executionOptions, CancellationToken? cancellationToken = null)
            {
                var planCaseIds = _planCaseIds();
                return _inner.RunTestCases(testCases.Where(t => IsSelected(t, planCaseIds)).ToList(),
                    executionMessageSink, executionOptions, cancellationToken);
            }
        }
    }
}
