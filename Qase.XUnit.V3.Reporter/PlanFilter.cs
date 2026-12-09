#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Qase.Csharp.Commons.Utils;
using Xunit.Sdk;
using Xunit.v3;

#if QASE_REQNROLL
namespace Qase.Reqnroll.Reporter.XUnit3
#else
namespace Qase.XUnit.V3.Reporter
#endif
{
    /// <summary>
    /// Wraps an xUnit v3 discoverer and executor so that tests outside <c>testops.plan.id</c> are neither
    /// reported nor run.
    /// </summary>
    internal static class PlanFilter
    {
        internal static bool IsSelected(ITestCase testCase, IReadOnlyCollection<long>? planCaseIds)
        {
            if (planCaseIds == null)
                return true;

            // Test cases that do not come from a method (none in xUnit itself) are left alone.
            var method = (testCase as IXunitTestCase)?.TestMethod.Method;
            return method == null || TestPlanSelection.IsSelected(TestPlanSelection.GetLinkedCaseIds(method), planCaseIds);
        }

        internal sealed class Discoverer : ITestFrameworkDiscoverer
        {
            private readonly ITestFrameworkDiscoverer _inner;
            private readonly Func<IReadOnlyCollection<long>?> _planCaseIds;

            internal Discoverer(ITestFrameworkDiscoverer inner, Func<IReadOnlyCollection<long>?> planCaseIds)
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

        internal sealed class Executor : ITestFrameworkExecutor
        {
            private readonly ITestFrameworkExecutor _inner;
            private readonly Func<IReadOnlyCollection<long>?> _planCaseIds;

            internal Executor(ITestFrameworkExecutor inner, Func<IReadOnlyCollection<long>?> planCaseIds)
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
