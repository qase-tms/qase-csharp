using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using Qase.Csharp.Commons.Models;

namespace Qase.Csharp.Commons.Core
{
    /// <summary>
    /// Collects information about the host system
    /// </summary>
    public static class HostInfo
    {
        /// <summary>
        /// Gets comprehensive information about the host system, including all versions
        /// Structure matches Java implementation for consistency
        /// </summary>
        /// <param name="version">The version of the application (currently unused, kept for compatibility)</param>
        /// <returns>HostInfoModel containing host information including all detected versions</returns>
        public static HostInfoModel GetHostInfo(string? version = null)
        {
            var model = new HostInfoModel
            {
                // machineName - hostname
                MachineName = Dns.GetHostName(),

                // release - OS version
                Release = Environment.OSVersion.ToString(),

                // version - detailed OS information
                Version = RuntimeInformation.OSDescription,

                // arch - architecture
                Arch = RuntimeInformation.OSArchitecture.ToString()
            };

            // system - OS name in lowercase (e.g., "windows", "linux", "macos")
            var osName = GetOsName();
            if (!string.IsNullOrWhiteSpace(osName))
            {
                model.System = osName!.ToLowerInvariant();
            }

            // language - runtime/.NET version
            var csharpVersion = GetCSharpVersion();
            if (!string.IsNullOrWhiteSpace(csharpVersion))
            {
                model.Language = csharpVersion;
            }

            // packageManager - NuGet version
            var buildToolVersion = GetNuGetVersion();
            if (!string.IsNullOrWhiteSpace(buildToolVersion))
            {
                model.PackageManager = buildToolVersion;
            }

            // framework - test framework version
            var (frameworkName, frameworkVersion) = DetectTestFramework();
            if (!string.IsNullOrWhiteSpace(frameworkName))
            {
                model.Framework = !string.IsNullOrWhiteSpace(frameworkVersion)
                    ? $"{frameworkName}={frameworkVersion}"
                    : frameworkName;
            }

            // reporter - reporter version
            var (reporterName, reporterVersion) = DetectReporter();
            if (!string.IsNullOrWhiteSpace(reporterVersion))
            {
                model.Reporter = reporterVersion;
            }

            // commons - commons library version
            var commonsVersion = GetCommonsVersion();
            if (!string.IsNullOrWhiteSpace(commonsVersion))
            {
                model.Commons = commonsVersion;
            }

            // apiClientV1 - API client v1 version
            var apiClientV1Version = GetApiClientV1Version();
            if (!string.IsNullOrWhiteSpace(apiClientV1Version))
            {
                model.ApiClientV1 = apiClientV1Version;
            }

            // apiClientV2 - API client v2 version
            var apiClientV2Version = GetApiClientV2Version();
            if (!string.IsNullOrWhiteSpace(apiClientV2Version))
            {
                model.ApiClientV2 = apiClientV2Version;
            }

            return model;
        }

        /// <summary>
        /// Gets OS name in a simplified format (e.g., "Windows", "Linux", "macOS")
        /// </summary>
        /// <returns>OS name or null if cannot be determined</returns>
        public static string? GetOsName()
        {
            try
            {
                if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                {
                    return "windows";
                }
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                {
                    return "linux";
                }
                else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                {
                    return "darwin";
                }
            }
            catch
            {
                // Fallback to OSDescription
            }

            // Fallback to OSDescription, but simplify it
            var osDescription = RuntimeInformation.OSDescription;
            if (!string.IsNullOrWhiteSpace(osDescription))
            {
                // Extract OS name from description (e.g., "Linux 5.10.0" -> "Linux")
                var parts = osDescription.Split(' ');
                if (parts.Length > 0)
                {
                    return parts[0];
                }
            }

            return null;
        }

        /// <summary>
        /// Gets the OS architecture
        /// </summary>
        /// <returns>OS architecture as string</returns>
        public static string GetArchitecture()
        {
            return RuntimeInformation.OSArchitecture.ToString();
        }

        /// <summary>
        /// Gets C#/.NET framework version
        /// </summary>
        /// <returns>Framework version or null if cannot be determined</returns>
        public static string? GetCSharpVersion()
        {
            try
            {
                // Try to get from environment or runtime
                // For .NET, we can use RuntimeInformation.FrameworkDescription
                var frameworkDescription = RuntimeInformation.FrameworkDescription;
                if (!string.IsNullOrWhiteSpace(frameworkDescription))
                {
                    // Extract version from framework description (e.g., ".NET 6.0.0" -> "6.0.0")
                    var parts = frameworkDescription.Split(' ');
                    if (parts.Length > 1)
                    {
                        return parts[parts.Length - 1];
                    }
                }
            }
            catch
            {
                // Ignore errors
            }

            return null;
        }

        /// <summary>
        /// Gets NuGet version (if available)
        /// </summary>
        /// <returns>NuGet version or null if not available</returns>
        public static string? GetNuGetVersion()
        {
            // NuGet version is typically not available at runtime
            // This would require checking installed NuGet CLI or package manager version
            // For now, return null to skip this parameter
            return null;
        }

        /// <summary>
        /// Gets the assembly version for a given assembly name
        /// </summary>
        /// <param name="assemblyName">The name of the assembly</param>
        /// <returns>Assembly version as string or null if not found</returns>
        public static string? GetAssemblyVersion(string assemblyName)
        {
            try
            {
                var assembly = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => a.GetName().Name == assemblyName);

                if (assembly != null)
                {
                    var version = assembly.GetName().Version;
                    if (version != null)
                    {
                        return version.ToString();
                    }
                }
            }
            catch
            {
                // Ignore errors when getting assembly version
            }

            return null;
        }

        /// <summary>
        /// Gets the API Client V1 version
        /// </summary>
        /// <returns>Version string or null if not found</returns>
        public static string? GetApiClientV1Version()
        {
            return GetAssemblyVersion("Qase.ApiClient.V1");
        }

        /// <summary>
        /// Gets the API Client V2 version
        /// </summary>
        /// <returns>Version string or null if not found</returns>
        public static string? GetApiClientV2Version()
        {
            return GetAssemblyVersion("Qase.ApiClient.V2");
        }

        /// <summary>
        /// Gets the Commons library version
        /// </summary>
        /// <returns>Version string or null if not found</returns>
        public static string? GetCommonsVersion()
        {
            return GetAssemblyVersion("Qase.Csharp.Commons");
        }

        /// <summary>
        /// Attempts to detect the test framework from loaded assemblies
        /// </summary>
        /// <returns>Tuple containing framework name and version, or (null, null) if not detected</returns>
        public static (string? framework, string? version) DetectTestFramework()
        {
            try
            {
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();

                // Check for xUnit
                var xunitAssembly = assemblies.FirstOrDefault(a => 
                    a.GetName().Name != null && 
                    a.GetName().Name.StartsWith("xunit", StringComparison.OrdinalIgnoreCase));
                
                if (xunitAssembly != null)
                {
                    var version = xunitAssembly.GetName().Version?.ToString();
                    return ("xunit", version);
                }

                // Check for NUnit
                var nunitAssembly = assemblies.FirstOrDefault(a => 
                    a.GetName().Name != null && 
                    a.GetName().Name.StartsWith("nunit", StringComparison.OrdinalIgnoreCase));
                
                if (nunitAssembly != null)
                {
                    var version = nunitAssembly.GetName().Version?.ToString();
                    return ("nunit", version);
                }

                // Check for MSTest
                var mstestAssembly = assemblies.FirstOrDefault(a => 
                {
                    var name = a.GetName().Name;
                    return name != null && 
                        (name.IndexOf("MSTest", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Microsoft.VisualStudio.TestPlatform", StringComparison.OrdinalIgnoreCase) >= 0);
                });
                
                if (mstestAssembly != null)
                {
                    var version = mstestAssembly.GetName().Version?.ToString();
                    return ("mstest", version);
                }
            }
            catch
            {
                // Ignore errors
            }

            return (null, null);
        }

        /// <summary>
        /// Attempts to detect the reporter name from loaded assemblies
        /// </summary>
        /// <returns>Tuple containing reporter name and version, or (null, null) if not detected</returns>
        public static (string? reporterName, string? version) DetectReporter()
        {
            try
            {
                return DetectReporter(AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName()));
            }
            catch
            {
                // Ignore errors
            }

            return (null, null);
        }

        internal static (string? reporterName, string? version) DetectReporter(IEnumerable<AssemblyName> loadedAssemblies)
        {
            var reporters = new (string assemblyName, string reporterName)[]
            {
                ("Qase.XUnit.V3.Reporter", "qase-xunitv3"),
                ("Qase.XUnit.Reporters", "qase-xunit"),
                ("Qase.NUnit.Reporter", "qase-nunit"),
                ("Qase.MSTest.Reporter", "qase-mstest"),
                ("Qase.ReqnrollPlugin", "qase-reqnroll"),
            };

            var loaded = loadedAssemblies.ToList();
            foreach (var (assemblyName, reporterName) in reporters)
            {
                // The xUnit v2 reporter ships as "qase.xunit.reporters", so the match must ignore case.
                var assembly = loaded.FirstOrDefault(a =>
                    string.Equals(a.Name, assemblyName, StringComparison.OrdinalIgnoreCase));
                if (assembly != null)
                {
                    return (reporterName, assembly.Version?.ToString());
                }
            }

            return (null, null);
        }
    }
} 
