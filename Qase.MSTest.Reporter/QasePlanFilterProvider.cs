#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading.Tasks;
using Microsoft.Testing.Platform.Builder;
using Microsoft.Testing.Platform.Extensions.Messages;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Qase.Csharp.Commons.Attributes;
using Qase.Csharp.Commons.Utils;

namespace Qase.MSTest.Reporter
{
    /// <summary>
    /// Limits the run to tests linked to the cases of <c>testops.plan.id</c> through an MTP test execution filter provider.
    /// </summary>
    /// <remarks>
    /// Filter providers exist from Microsoft.Testing.Platform 2.4 (MSTest 4.4), but each MSTest release only
    /// works with its own MTP version, so the reporter keeps referencing MTP 2.0 and reaches the provider API
    /// through reflection when the test project's MTP has it.
    /// </remarks>
    internal static class QasePlanFilterProvider
    {
        private const string RequestsNamespace = "Microsoft.Testing.Platform.Requests.";

        /// <summary>
        /// Registers the provider; returns false when this MTP version cannot filter tests.
        /// </summary>
        internal static bool TryRegister(ITestApplicationBuilder builder)
        {
            var platform = typeof(ITestApplicationBuilder).Assembly;
            var providerType = platform.GetType(RequestsNamespace + "ITestExecutionFilterProvider");
            var register = platform.GetType("Microsoft.Testing.Platform.Helpers.TestApplicationBuilderExtensions")
                ?.GetMethod("AddTestExecutionFilterProvider");
            if (providerType == null || register == null)
                return false;

            var provider = PlanFilterProxy.Create(providerType, new Selector(TestPlanSelection.GetCaseIds, Assembly.GetEntryAssembly));
            var factoryType = typeof(Func<,>).MakeGenericType(typeof(IServiceProvider), providerType);
            var factory = Expression.Lambda(factoryType, Expression.Constant(provider, providerType),
                Expression.Parameter(typeof(IServiceProvider))).Compile();

            register.Invoke(null, new object[] { builder, factory });
            return true;
        }

        internal static IEnumerable<string> SelectTestNames(Assembly assembly, IReadOnlyCollection<long> planCaseIds)
        {
            foreach (var type in GetLoadableTypes(assembly))
            {
                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (!method.IsDefined(typeof(TestMethodAttribute), true))
                        continue;

                    if (TestPlanSelection.IsSelected(GetCaseIds(method), planCaseIds))
                        yield return $"{type.FullName}.{method.Name}";
                }
            }
        }

        private static IEnumerable<long> GetCaseIds(MethodInfo method)
        {
            var ids = method.GetCustomAttribute<QaseIdsAttribute>()?.Ids ?? Enumerable.Empty<long>();
            // Reqnroll turns @QaseId:N scenario tags into TestCategory("QaseId:N").
            var categories = method.GetCustomAttributes<TestCategoryAttribute>(true)
                .Concat(method.DeclaringType?.GetCustomAttributes<TestCategoryAttribute>(true) ?? Enumerable.Empty<TestCategoryAttribute>())
                .SelectMany(c => c.TestCategories);
            return ids.Concat(TestPlanSelection.ParseTagIds(categories));
        }

        private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                return ex.Types.Where(t => t != null)!;
            }
        }

        /// <summary>
        /// Decides the test names to run for one request; null leaves the request unconstrained.
        /// </summary>
        internal sealed class Selector
        {
            private readonly Func<IReadOnlyCollection<long>?> _planCaseIds;
            private readonly Func<Assembly?> _testAssembly;

            internal Selector(Func<IReadOnlyCollection<long>?> planCaseIds, Func<Assembly?> testAssembly)
            {
                _planCaseIds = planCaseIds;
                _testAssembly = testAssembly;
            }

            internal string[]? Select(bool fromIde)
            {
                // MTP rejects provider filters on IDE (JSON-RPC) requests.
                if (fromIde)
                    return null;

                var planCaseIds = _planCaseIds();
                var assembly = _testAssembly();
                if (planCaseIds == null || assembly == null)
                    return null;

                var names = SelectTestNames(assembly, planCaseIds).ToArray();
                Console.WriteLine($"[Qase] Running only the {names.Length} test method(s) linked to a case of the test plan.");
                return names;
            }
        }
    }

    /// <summary>
    /// Implements MTP's ITestExecutionFilterProvider at runtime. Public only because DispatchProxy requires it.
    /// </summary>
    public class PlanFilterProxy : DispatchProxy
    {
        private QasePlanFilterProvider.Selector? _selector;
        private Type? _filterType;
        private Type? _uidListFilterType;

        internal static object Create(Type providerType, QasePlanFilterProvider.Selector selector)
        {
            // .NET 7+ adds a non-generic Create(Type, Type) overload.
            var create = typeof(DispatchProxy).GetMethods()
                .Single(m => m.Name == nameof(DispatchProxy.Create) && m.IsGenericMethodDefinition)
                .MakeGenericMethod(providerType, typeof(PlanFilterProxy));
            var proxy = (PlanFilterProxy)create.Invoke(null, null)!;
            var platform = providerType.Assembly;
            proxy._selector = selector;
            proxy._filterType = platform.GetType("Microsoft.Testing.Platform.Requests.ITestExecutionFilter", true);
            proxy._uidListFilterType = platform.GetType("Microsoft.Testing.Platform.Requests.TestNodeUidListFilter", true);
            return proxy;
        }

        /// <inheritdoc />
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case "get_Uid":
                    return "qase-mstest-plan-filter";
                case "get_Version":
                    return typeof(PlanFilterProxy).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
                case "get_DisplayName":
                    return "Qase test plan filter";
                case "get_Description":
                    return "Runs only the tests linked to the cases of the configured Qase test plan";
                case "IsEnabledAsync":
                    return Task.FromResult(true);
                case "GetFilterAsync":
                    return GetFilter(args![0]!);
                default:
                    throw new NotSupportedException(targetMethod?.Name);
            }
        }

        private object GetFilter(object context)
        {
            var origin = context.GetType().GetProperty("Origin")?.GetValue(context)?.ToString();
            var names = _selector!.Select(origin == "Server");

            // MSTest matches a UID that is not its own hash against the fully qualified test name,
            // so every data row of a selected method runs. An empty list selects no tests.
            var filter = names == null
                ? null
                : Activator.CreateInstance(_uidListFilterType!, new object[] { names.Select(n => new TestNodeUid(n)).ToArray() });

            return typeof(Task).GetMethod(nameof(Task.FromResult))!
                .MakeGenericMethod(_filterType!)
                .Invoke(null, new[] { filter })!;
        }
    }
}
