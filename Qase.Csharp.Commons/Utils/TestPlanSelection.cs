#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Qase.Csharp.Commons.Attributes;
using Qase.Csharp.Commons.Config;
using Qase.Csharp.Commons.Reporters;

namespace Qase.Csharp.Commons.Utils
{
    /// <summary>
    /// Decides which tests run when <c>testops.plan.id</c> is set: only tests linked to a case of that plan.
    /// </summary>
    public static class TestPlanSelection
    {
        private const string QaseIdTagPrefix = "qaseid:";

        private static readonly object Lock = new object();
        private static bool _loaded;
        private static HashSet<long>? _caseIds;

        // Replaced in tests; production reads the plan through the reporter's API client.
        internal static Func<QaseConfig, Task<List<long>>> Loader = CoreReporterFactory.GetPlanCaseIdsAsync;

        /// <summary>
        /// Returns the case IDs of the configured plan, or null when every test should run:
        /// no plan is set, the mode is not testops, or the plan could not be read or is empty.
        /// </summary>
        public static IReadOnlyCollection<long>? GetCaseIds()
        {
            lock (Lock)
            {
                if (!_loaded)
                {
                    _caseIds = Load(CoreReporterFactory.GetConfig());
                    _loaded = true;
                }

                return _caseIds;
            }
        }

        /// <summary>
        /// True when any of the test's Qase IDs belongs to the plan.
        /// </summary>
        public static bool IsSelected(IEnumerable<long>? testCaseIds, IReadOnlyCollection<long> planCaseIds)
        {
            return testCaseIds != null && testCaseIds.Any(planCaseIds.Contains);
        }

        /// <summary>
        /// Reads Qase IDs from category tags such as <c>QaseId:12</c> or <c>QaseId:12,13</c>,
        /// which Reqnroll turns into framework categories.
        /// </summary>
        public static IEnumerable<long> ParseTagIds(IEnumerable<string>? tags)
        {
            if (tags == null)
                yield break;

            foreach (var tag in tags)
            {
                if (tag == null || !tag.StartsWith(QaseIdTagPrefix, StringComparison.OrdinalIgnoreCase))
                    continue;

                foreach (var part in tag.Substring(QaseIdTagPrefix.Length).Split(','))
                {
                    if (long.TryParse(part.Trim(), out var id))
                        yield return id;
                }
            }
        }

        /// <summary>
        /// Qase IDs of a test method: <c>[QaseIds]</c>, plus <c>QaseId:N</c> values of any category or trait
        /// attribute on the method or its class, which is where Reqnroll puts scenario tags.
        /// </summary>
        public static IEnumerable<long> GetLinkedCaseIds(MethodInfo method)
        {
            var ids = method.GetCustomAttribute<QaseIdsAttribute>()?.Ids ?? Enumerable.Empty<long>();
            var tags = method.GetCustomAttributesData()
                .Concat(method.DeclaringType?.GetCustomAttributesData() ?? Enumerable.Empty<CustomAttributeData>())
                .SelectMany(a => a.ConstructorArguments)
                .SelectMany(ExpandStrings);
            return ids.Concat(ParseTagIds(tags));
        }

        private static IEnumerable<string> ExpandStrings(CustomAttributeTypedArgument argument)
        {
            if (argument.Value is string value)
                yield return value;
            else if (argument.Value is IEnumerable<CustomAttributeTypedArgument> items)
                foreach (var item in items)
                    if (item.Value is string itemValue)
                        yield return itemValue;
        }

        internal static void Reset()
        {
            lock (Lock)
            {
                _loaded = false;
                _caseIds = null;
            }
        }

        internal static HashSet<long>? Load(QaseConfig config)
        {
            var planId = config.TestOps.Plan.Id;
            if (config.Mode != Mode.TestOps || !planId.HasValue || planId.Value <= 0)
                return null;

            try
            {
                // Callers are framework hooks without a synchronization context, so blocking cannot deadlock.
                var ids = Loader(config).GetAwaiter().GetResult();
                if (ids.Count == 0)
                {
                    Console.Error.WriteLine($"[Qase] Test plan {planId} has no cases or could not be read; running all tests.");
                    return null;
                }

                return new HashSet<long>(ids);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[Qase] Failed to read test plan {planId}; running all tests: {ex.Message}");
                return null;
            }
        }
    }
}
