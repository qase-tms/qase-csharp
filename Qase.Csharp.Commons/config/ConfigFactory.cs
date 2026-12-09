using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Qase.Csharp.Commons.Core;
using Qase.Csharp.Commons.Utils;

namespace Qase.Csharp.Commons.Config
{
    /// <summary>
    /// Factory for creating configuration instances
    /// </summary>
    public static class ConfigFactory
    {
        private const string CONFIG_FILE_NAME = "qase.config.json";
        private const int MinBatchSize = 1;
        private const int MaxBatchSize = 200;

        [ThreadStatic]
        private static bool _fileLoggingConfigured;

        /// <summary>
        /// Loads configuration from all available sources
        /// </summary>
        /// <returns>Configuration instance</returns>
        public static QaseConfig LoadConfig()
        {
            try
            {
                _fileLoggingConfigured = false;

                // Create a default config instance
                var qaseConfig = new QaseConfig();

                // Load from file
                qaseConfig = LoadFromFile(qaseConfig);

                // Load from environment variables
                qaseConfig = LoadFromEnv(qaseConfig);

                // Load from system properties
                qaseConfig = LoadFromSystemProperties(qaseConfig);

                // Documented default: file logging follows debug unless it was set explicitly.
                if (qaseConfig.Debug && !_fileLoggingConfigured && GetEnv("QASE_LOGGING_FILE", null) == null)
                {
                    qaseConfig.Logging.File = true;
                }

                // Validate configuration
                ValidateConfig(qaseConfig);

                return qaseConfig;
            }
            catch (Exception e)
            {
                // A broken config must never abort the user's test run.
                Console.Error.WriteLine($"qase: Failed to load configuration, reporting is disabled: {e.Message}");
                return new QaseConfig { Mode = Mode.Off, Fallback = Mode.Off };
            }
        }

        /// <summary>
        /// Loads configuration from a file
        /// </summary>
        /// <param name="qaseConfig">Configuration to update</param>
        /// <returns>Updated configuration</returns>
        private static QaseConfig LoadFromFile(QaseConfig qaseConfig)
        {
            if (!CheckFile())
            {
                return qaseConfig;
            }

            try
            {
                var filePath = Path.Combine(Directory.GetCurrentDirectory(), CONFIG_FILE_NAME);
                var jsonString = File.ReadAllText(filePath);
                ApplyJsonConfig(qaseConfig, JsonDocument.Parse(jsonString).RootElement);
            }
            catch (Exception e)
            {
                // Use direct console output for critical configuration errors
                // This ensures the error is always visible to the user
                Console.Error.WriteLine($"qase: Error reading configuration file: {e.Message}");
            }

            return qaseConfig;
        }

        /// <summary>
        /// Checks if the configuration file exists
        /// </summary>
        /// <returns>True if file exists, false otherwise</returns>
        private static bool CheckFile()
        {
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), CONFIG_FILE_NAME);
            return File.Exists(filePath);
        }

        /// <summary>
        /// Loads configuration from environment variables
        /// </summary>
        /// <param name="qaseConfig">Configuration to update</param>
        /// <returns>Updated configuration</returns>
        private static QaseConfig LoadFromEnv(QaseConfig qaseConfig)
        {
            string? envMode = GetEnv("QASE_MODE", null);
            if (envMode != null)
            {
                TryApply("QASE_MODE", envMode, qaseConfig.SetMode);
            }

            string? envFallback = GetEnv("QASE_FALLBACK", null);
            if (envFallback != null)
            {
                TryApply("QASE_FALLBACK", envFallback, qaseConfig.SetFallback);
            }

            qaseConfig.Environment = GetEnv("QASE_ENVIRONMENT", qaseConfig.Environment);
            qaseConfig.RootSuite = GetEnv("QASE_ROOT_SUITE", qaseConfig.RootSuite);
            qaseConfig.Debug = GetBooleanEnv("QASE_DEBUG", qaseConfig.Debug);
            qaseConfig.CaptureLogs = GetBooleanEnv("QASE_CAPTURE_LOGS", qaseConfig.CaptureLogs);
            qaseConfig.NativeAttachments = GetBooleanEnv("QASE_NATIVE_ATTACHMENTS", qaseConfig.NativeAttachments);

            // TestOps settings
            qaseConfig.TestOps.Project = GetEnv("QASE_TESTOPS_PROJECT", qaseConfig.TestOps.Project);
            qaseConfig.TestOps.Defect = GetBooleanEnv("QASE_TESTOPS_DEFECT", qaseConfig.TestOps.Defect);
            qaseConfig.TestOps.Api.Token = GetEnv("QASE_TESTOPS_API_TOKEN", qaseConfig.TestOps.Api.Token);
            qaseConfig.TestOps.Api.Host = GetEnv("QASE_TESTOPS_API_HOST", qaseConfig.TestOps.Api.Host);
            qaseConfig.TestOps.Api.Timeout = GetIntEnvOrDefault("QASE_TESTOPS_API_TIMEOUT", qaseConfig.TestOps.Api.Timeout);
            qaseConfig.TestOps.Api.Retries = GetIntEnvOrDefault("QASE_TESTOPS_API_RETRIES", qaseConfig.TestOps.Api.Retries);
            qaseConfig.TestOps.Api.RetryBackoff = GetDoubleEnvOrDefault("QASE_TESTOPS_API_RETRY_BACKOFF", qaseConfig.TestOps.Api.RetryBackoff);
            qaseConfig.TestOps.Run.Title = GetEnv("QASE_TESTOPS_RUN_TITLE", qaseConfig.TestOps.Run.Title);
            qaseConfig.TestOps.Run.Description = GetEnv("QASE_TESTOPS_RUN_DESCRIPTION", qaseConfig.TestOps.Run.Description);
            qaseConfig.TestOps.Run.Id = GetLongEnv("QASE_TESTOPS_RUN_ID", qaseConfig.TestOps.Run.Id);
            qaseConfig.TestOps.Run.Complete = GetBooleanEnv("QASE_TESTOPS_RUN_COMPLETE", qaseConfig.TestOps.Run.Complete);
            qaseConfig.TestOps.Run.Tags = GetListEnv("QASE_TESTOPS_RUN_TAGS", qaseConfig.TestOps.Run.Tags);
            qaseConfig.TestOps.ShowPublicReportLink = GetBooleanEnv("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", qaseConfig.TestOps.ShowPublicReportLink);
            // Try separate environment variables first, then fallback to combined variable
            qaseConfig.TestOps.Run.ExternalLink = GetExternalLinkFromSeparateEnvVars(qaseConfig.TestOps.Run.ExternalLink) 
                ?? GetExternalLinkEnv("QASE_TESTOPS_RUN_EXTERNAL_LINK", qaseConfig.TestOps.Run.ExternalLink);
            qaseConfig.TestOps.Configurations.Values = GetConfigurationListEnv("QASE_TESTOPS_CONFIGURATIONS_VALUES", qaseConfig.TestOps.Configurations.Values);
            qaseConfig.TestOps.Configurations.CreateIfNotExists = GetBooleanEnv("QASE_TESTOPS_CONFIGURATIONS_CREATE_IF_NOT_EXISTS", qaseConfig.TestOps.Configurations.CreateIfNotExists);
            qaseConfig.TestOps.Plan.Id = GetLongEnv("QASE_TESTOPS_PLAN_ID", qaseConfig.TestOps.Plan.Id);
            qaseConfig.TestOps.Batch.Size = GetIntEnv("QASE_TESTOPS_BATCH_SIZE", qaseConfig.TestOps.Batch.Size);
            qaseConfig.TestOps.StatusFilter = GetListEnv("QASE_TESTOPS_STATUS_FILTER", qaseConfig.TestOps.StatusFilter);

            // Status mapping settings
            var statusMappingEnv = GetEnv("QASE_STATUS_MAPPING", null);
            if (!string.IsNullOrEmpty(statusMappingEnv))
            {
                var statusMapping = StatusMappingUtils.ParseStatusMappingFromEnv(statusMappingEnv);
                foreach (var kvp in statusMapping)
                {
                    qaseConfig.StatusMapping[kvp.Key] = kvp.Value;
                }
            }

            // Report settings
            string? driverStr = GetEnv("QASE_REPORT_DRIVER", null);
            if (driverStr != null)
            {
                TryApply("QASE_REPORT_DRIVER", driverStr, qaseConfig.Report.SetDriver);
            }

            string? formatStr = GetEnv("QASE_REPORT_CONNECTION_FORMAT", null);
            if (formatStr != null)
            {
                TryApply("QASE_REPORT_CONNECTION_FORMAT", formatStr, qaseConfig.Report.Connection.Local.SetFormat);
            }

            qaseConfig.Report.Connection.Local.Path = GetEnv("QASE_REPORT_CONNECTION_PATH", qaseConfig.Report.Connection.Local.Path);

            // Logging settings
            qaseConfig.Logging.Console = GetBooleanEnv("QASE_LOGGING_CONSOLE", qaseConfig.Logging.Console);
            qaseConfig.Logging.File = GetBooleanEnv("QASE_LOGGING_FILE", qaseConfig.Logging.File);

            return qaseConfig;
        }

        /// <summary>
        /// Loads configuration from system properties
        /// </summary>
        /// <param name="qaseConfig">Configuration to update</param>
        /// <returns>Updated configuration</returns>
        private static QaseConfig LoadFromSystemProperties(QaseConfig qaseConfig)
        {
            // В C# нет прямого эквивалента Java System.getProperty
            // Мы можем использовать AppSettings из .NET Core или другие подходы
            // В данной реализации просто оставим заглушку

            // Примечание: если потребуется реальная реализация,
            // ее можно добавить здесь, используя ConfigurationManager или аналогичный механизм

            return qaseConfig;
        }

        /// <summary>
        /// Validates the configuration
        /// </summary>
        /// <param name="qaseConfig">Configuration to validate</param>
        private static void ValidateConfig(QaseConfig qaseConfig)
        {
            var hasCredentials = !string.IsNullOrEmpty(qaseConfig.TestOps?.Project) &&
                                 !string.IsNullOrEmpty(qaseConfig.TestOps?.Api?.Token);

            if (!hasCredentials && (qaseConfig.Mode == Mode.TestOps || qaseConfig.Fallback == Mode.TestOps))
            {
                Console.Error.WriteLine("qase: Project code and API token are required for TestOps mode");

                // Only the TestOps side is unusable; a local report can still be written.
                if (qaseConfig.Mode == Mode.TestOps)
                {
                    qaseConfig.Mode = qaseConfig.Fallback == Mode.Report ? Mode.Report : Mode.Off;
                }

                qaseConfig.Fallback = Mode.Off;
            }

            if (qaseConfig.Fallback == qaseConfig.Mode)
            {
                qaseConfig.Fallback = Mode.Off;
            }

            var batchSize = qaseConfig.TestOps!.Batch.Size;
            if (batchSize < MinBatchSize || batchSize > MaxBatchSize)
            {
                var clamped = Math.Max(MinBatchSize, Math.Min(MaxBatchSize, batchSize));
                Console.Error.WriteLine(
                    $"qase: Batch size {batchSize} is outside {MinBatchSize}..{MaxBatchSize}, using {clamped}");
                qaseConfig.TestOps.Batch.Size = clamped;
            }
        }

        private static void TryApply(string key, string value, Action<string> apply)
        {
            try
            {
                apply(value);
            }
            catch (ArgumentException)
            {
                Console.Error.WriteLine($"qase: Ignoring invalid value '{value}' for {key}");
            }
        }

        /// <summary>
        /// Gets an environment variable or returns default value
        /// </summary>
        /// <param name="key">Environment variable name</param>
        /// <param name="defaultValue">Default value</param>
        /// <returns>Environment variable value or default</returns>
        private static string? GetEnv(string key, string? defaultValue)
        {
            // CI systems commonly export unset inputs as empty strings.
            var value = Environment.GetEnvironmentVariable(key);
            return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
        }

        /// <summary>
        /// Gets a list environment variable or returns default value
        /// </summary>
        /// <param name="key">Environment variable name</param>
        /// <param name="defaultValue">Default value</param>
        /// <returns>Environment variable value as list or default</returns>
        private static List<string> GetListEnv(string key, List<string> defaultValue)
        {
            var value = GetEnv(key, null);
            return value != null
                ? value.Split(',').Select(v => v.Trim()).Where(v => v.Length > 0).ToList()
                : defaultValue;
        }

        /// <summary>
        /// Gets a boolean environment variable or returns default value
        /// </summary>
        /// <param name="key">Environment variable name</param>
        /// <param name="defaultValue">Default value</param>
        /// <returns>Environment variable value as boolean or default</returns>
        private static bool GetBooleanEnv(string key, bool defaultValue)
        {
            var value = GetEnv(key, null);
            if (value == null)
                return defaultValue;

            switch (value.Trim().ToLowerInvariant())
            {
                case "true":
                case "1":
                case "yes":
                case "on":
                    return true;
                case "false":
                case "0":
                case "no":
                case "off":
                    return false;
                default:
                    Console.Error.WriteLine($"qase: Ignoring invalid boolean '{value}' for {key}");
                    return defaultValue;
            }
        }

        /// <summary>
        /// Gets an integer environment variable or returns default value
        /// </summary>
        /// <param name="key">Environment variable name</param>
        /// <param name="defaultValue">Default value</param>
        /// <returns>Environment variable value as integer or default</returns>
        private static int GetIntEnv(string key, int defaultValue)
        {
            var value = GetEnv(key, null);
            if (value == null)
                return defaultValue;

            if (int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
                return result;

            Console.Error.WriteLine($"qase: Ignoring invalid integer '{value}' for {key}");
            return defaultValue;
        }

        /// <summary>
        /// Gets an integer environment variable, keeping the default when the value is not a number
        /// </summary>
        /// <param name="key">Environment variable name</param>
        /// <param name="defaultValue">Default value</param>
        /// <returns>Environment variable value as integer or default</returns>
        private static int GetIntEnvOrDefault(string key, int defaultValue)
        {
            var value = GetEnv(key, null);
            if (value != null && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
            {
                return result;
            }

            return defaultValue;
        }

        /// <summary>
        /// Gets a double environment variable, keeping the default when the value is not a number
        /// </summary>
        /// <param name="key">Environment variable name</param>
        /// <param name="defaultValue">Default value</param>
        /// <returns>Environment variable value as double or default</returns>
        private static double GetDoubleEnvOrDefault(string key, double defaultValue)
        {
            var value = GetEnv(key, null);
            if (value != null && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
            {
                return result;
            }

            return defaultValue;
        }

        /// <summary>
        /// Gets a long environment variable or returns default value
        /// </summary>
        /// <param name="key">Environment variable name</param>
        /// <param name="defaultValue">Default value</param>
        /// <returns>Environment variable value as long or default</returns>
        private static long? GetLongEnv(string key, long? defaultValue)
        {
            var value = GetEnv(key, null);
            if (value == null)
                return defaultValue;

            if (long.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
                return result;

            Console.Error.WriteLine($"qase: Ignoring invalid integer '{value}' for {key}");
            return defaultValue;
        }

        /// <summary>
        /// Gets a list of long environment variable or returns default value
        /// </summary>
        /// <param name="key">Environment variable name</param>
        /// <param name="defaultValue">Default value</param>
        /// <returns>Environment variable value as list of long or default</returns>
        private static List<ConfigurationItem> GetConfigurationListEnv(string key, List<ConfigurationItem> defaultValue)
        {
            var value = GetEnv(key, null);
            if (value == null) return defaultValue;
            
            try
            {
                var configurations = new List<ConfigurationItem>();
                var pairs = value.Split(',');
                
                foreach (var pair in pairs)
                {
                    var trimmedPair = pair.Trim();
                    if (string.IsNullOrEmpty(trimmedPair)) continue;
                    
                    var parts = trimmedPair.Split('=');
                    if (parts.Length == 2)
                    {
                        configurations.Add(new ConfigurationItem
                        {
                            Name = parts[0].Trim(),
                            Value = parts[1].Trim()
                        });
                    }
                }
                
                return configurations;
            }
            catch
            {
                return defaultValue;
            }
        }

        /// <summary>
        /// Applies JSON configuration to the config object
        /// </summary>
        /// <param name="qaseConfig">Configuration to update</param>
        /// <param name="json">JSON element to read from</param>
        private static void ApplyJsonConfig(QaseConfig qaseConfig, JsonElement json)
        {
            if (json.TryGetPropertyIgnoreCase("mode", out var modeElement) && modeElement.ValueKind == JsonValueKind.String)
            {
                string? mode = modeElement.GetString();
                if (mode != null)
                {
                    TryApply("mode", mode, qaseConfig.SetMode);
                }
            }

            if (json.TryGetPropertyIgnoreCase("fallback", out var fallbackElement) && fallbackElement.ValueKind == JsonValueKind.String)
            {
                string? fallback = fallbackElement.GetString();
                if (fallback != null)
                {
                    TryApply("fallback", fallback, qaseConfig.SetFallback);
                }
            }

            if (json.TryGetPropertyIgnoreCase("environment", out var envElement) && envElement.ValueKind == JsonValueKind.String)
            {
                qaseConfig.Environment = envElement.GetString();
            }

            if (json.TryGetPropertyIgnoreCase("rootSuite", out var rootSuiteElement) && rootSuiteElement.ValueKind == JsonValueKind.String)
            {
                qaseConfig.RootSuite = rootSuiteElement.GetString();
            }

            if (json.TryGetPropertyIgnoreCase("debug", out var debugElement) && debugElement.ValueKind == JsonValueKind.True)
            {
                qaseConfig.Debug = true;
            }

            if (json.TryGetPropertyIgnoreCase("captureLogs", out var captureLogsElement) &&
                (captureLogsElement.ValueKind == JsonValueKind.True || captureLogsElement.ValueKind == JsonValueKind.False))
            {
                qaseConfig.CaptureLogs = captureLogsElement.ValueKind == JsonValueKind.True;
            }

            if (json.TryGetPropertyIgnoreCase("nativeAttachments", out var nativeAttachmentsElement) &&
                (nativeAttachmentsElement.ValueKind == JsonValueKind.True || nativeAttachmentsElement.ValueKind == JsonValueKind.False))
            {
                qaseConfig.NativeAttachments = nativeAttachmentsElement.ValueKind == JsonValueKind.True;
            }

            if (json.TryGetPropertyIgnoreCase("statusMapping", out var statusMappingElement) && statusMappingElement.ValueKind == JsonValueKind.Object)
            {
                var statusMapping = StatusMappingUtils.ParseStatusMappingFromJson(statusMappingElement);
                foreach (var kvp in statusMapping)
                {
                    qaseConfig.StatusMapping[kvp.Key] = kvp.Value;
                }
            }

            if (json.TryGetPropertyIgnoreCase("testops", out var testopsElement))
            {
                if (testopsElement.TryGetPropertyIgnoreCase("project", out var projectElement) &&
                    projectElement.ValueKind == JsonValueKind.String)
                {
                    qaseConfig.TestOps.Project = projectElement.GetString();
                }

                // Documented at the testops level; the run level is kept for existing configs.
                if (testopsElement.TryGetPropertyIgnoreCase("showPublicReportLink", out var testopsShowLinkElement) &&
                    testopsShowLinkElement.ValueKind == JsonValueKind.True)
                {
                    qaseConfig.TestOps.ShowPublicReportLink = true;
                }

                if (testopsElement.TryGetPropertyIgnoreCase("defect", out var defectElement) &&
                    defectElement.ValueKind == JsonValueKind.True)
                {
                    qaseConfig.TestOps.Defect = true;
                }

                if (testopsElement.TryGetPropertyIgnoreCase("api", out var apiElement))
                {
                    if (apiElement.TryGetPropertyIgnoreCase("token", out var tokenElement) &&
                        tokenElement.ValueKind == JsonValueKind.String)
                    {
                        qaseConfig.TestOps.Api.Token = tokenElement.GetString();
                    }

                    if (apiElement.TryGetPropertyIgnoreCase("host", out var hostElement) &&
                        hostElement.ValueKind == JsonValueKind.String)
                    {
                        qaseConfig.TestOps.Api.Host = hostElement.GetString();
                    }

                    if (apiElement.TryGetPropertyIgnoreCase("timeout", out var timeoutElement) &&
                        timeoutElement.ValueKind == JsonValueKind.Number)
                    {
                        qaseConfig.TestOps.Api.Timeout = timeoutElement.GetInt32();
                    }

                    if (apiElement.TryGetPropertyIgnoreCase("retries", out var retriesElement) &&
                        retriesElement.ValueKind == JsonValueKind.Number)
                    {
                        qaseConfig.TestOps.Api.Retries = retriesElement.GetInt32();
                    }

                    if (apiElement.TryGetPropertyIgnoreCase("retryBackoff", out var retryBackoffElement) &&
                        retryBackoffElement.ValueKind == JsonValueKind.Number)
                    {
                        qaseConfig.TestOps.Api.RetryBackoff = retryBackoffElement.GetDouble();
                    }
                }

                if (testopsElement.TryGetPropertyIgnoreCase("run", out var runElement))
                {
                    if (runElement.TryGetPropertyIgnoreCase("id", out var idElement) &&
                        idElement.ValueKind == JsonValueKind.Number)
                    {
                        qaseConfig.TestOps.Run.Id = idElement.GetInt64();
                    }

                    if (runElement.TryGetPropertyIgnoreCase("title", out var titleElement) &&
                        titleElement.ValueKind == JsonValueKind.String)
                    {
                        qaseConfig.TestOps.Run.Title = titleElement.GetString();
                    }

                    if (runElement.TryGetPropertyIgnoreCase("description", out var descElement) &&
                        descElement.ValueKind == JsonValueKind.String)
                    {
                        qaseConfig.TestOps.Run.Description = descElement.GetString();
                    }

                    if (runElement.TryGetPropertyIgnoreCase("complete", out var completeElement))
                    {
                        if (completeElement.ValueKind == JsonValueKind.True)
                        {
                            qaseConfig.TestOps.Run.Complete = true;
                        }
                        else if (completeElement.ValueKind == JsonValueKind.False)
                        {
                            qaseConfig.TestOps.Run.Complete = false;
                        }
                    }

                    if (runElement.TryGetPropertyIgnoreCase("tags", out var tagsElement) &&
                        tagsElement.ValueKind == JsonValueKind.Array)
                    {
                        qaseConfig.TestOps.Run.Tags = tagsElement.EnumerateArray()
                            .Select(t => t.GetString() ?? "")
                            .Where(t => !string.IsNullOrEmpty(t))
                            .ToList();
                    }

                    if (runElement.TryGetPropertyIgnoreCase("externalLink", out var externalLinkElement) &&
                        externalLinkElement.ValueKind == JsonValueKind.Object)
                    {
                        qaseConfig.TestOps.Run.ExternalLink = ParseExternalLinkFromJson(externalLinkElement);
                    }

                    if (runElement.TryGetPropertyIgnoreCase("showPublicReportLink", out var showPublicReportLinkElement) &&
                        showPublicReportLinkElement.ValueKind == JsonValueKind.True)
                    {
                        qaseConfig.TestOps.ShowPublicReportLink = true;
                    }
                }

                if (testopsElement.TryGetPropertyIgnoreCase("plan", out var planElement))
                {
                    if (planElement.TryGetPropertyIgnoreCase("id", out var idElement) &&
                        idElement.ValueKind == JsonValueKind.Number)
                    {
                        qaseConfig.TestOps.Plan.Id = idElement.GetInt64();
                    }
                }

                if (testopsElement.TryGetPropertyIgnoreCase("batch", out var batchElement))
                {
                    if (batchElement.TryGetPropertyIgnoreCase("size", out var sizeElement) &&
                        sizeElement.ValueKind == JsonValueKind.Number)
                    {
                        qaseConfig.TestOps.Batch.Size = sizeElement.GetInt32();
                    }
                }

                if (testopsElement.TryGetPropertyIgnoreCase("configurations", out var configurationsElement))
                {
                    if (configurationsElement.ValueKind == JsonValueKind.Object)
                    {
                        // Object format: "configurations": { "values": [...], "createIfNotExists": true }
                        if (configurationsElement.TryGetPropertyIgnoreCase("values", out var valuesElement) &&
                            valuesElement.ValueKind == JsonValueKind.Array)
                        {
                            qaseConfig.TestOps.Configurations.Values = valuesElement.EnumerateArray()
                                .Where(e => e.ValueKind == JsonValueKind.Object)
                                .Select(e => new ConfigurationItem
                                {
                                    Name = e.TryGetPropertyIgnoreCase("name", out var nameElement) ? nameElement.GetString() ?? "" : "",
                                    Value = e.TryGetPropertyIgnoreCase("value", out var valueElement) ? valueElement.GetString() ?? "" : ""
                                })
                                .Where(c => !string.IsNullOrEmpty(c.Name) && !string.IsNullOrEmpty(c.Value))
                                .ToList();
                        }

                        if (configurationsElement.TryGetPropertyIgnoreCase("createIfNotExists", out var createIfNotExistsElement) &&
                            createIfNotExistsElement.ValueKind == JsonValueKind.True)
                        {
                            qaseConfig.TestOps.Configurations.CreateIfNotExists = true;
                        }
                    }
                }

                if (testopsElement.TryGetPropertyIgnoreCase("statusFilter", out var statusFilterElement) &&
                    statusFilterElement.ValueKind == JsonValueKind.Array)
                {
                    qaseConfig.TestOps.StatusFilter = statusFilterElement.EnumerateArray()
                        .Where(e => e.ValueKind == JsonValueKind.String)
                        .Select(e => e.GetString() ?? "")
                        .Where(s => !string.IsNullOrEmpty(s))
                        .ToList();
                }
            }

            if (json.TryGetPropertyIgnoreCase("report", out var reportElement))
            {
                if (reportElement.TryGetPropertyIgnoreCase("driver", out var driverElement) &&
                    driverElement.ValueKind == JsonValueKind.String)
                {
                    string? driver = driverElement.GetString();
                    if (driver != null)
                    {
                        TryApply("report.driver", driver, qaseConfig.Report.SetDriver);
                    }
                }

                if (reportElement.TryGetPropertyIgnoreCase("connection", out var connectionElement))
                {
                    if (connectionElement.TryGetPropertyIgnoreCase("local", out var localElement))
                    {
                        if (localElement.TryGetPropertyIgnoreCase("format", out var formatElement) &&
                            formatElement.ValueKind == JsonValueKind.String)
                        {
                            string? format = formatElement.GetString();
                            if (format != null)
                            {
                                TryApply("report.connection.local.format", format, qaseConfig.Report.Connection.Local.SetFormat);
                            }
                        }

                        if (localElement.TryGetPropertyIgnoreCase("path", out var pathElement) &&
                            pathElement.ValueKind == JsonValueKind.String)
                        {
                            qaseConfig.Report.Connection.Local.Path = pathElement.GetString();
                        }
                    }
                }
            }

            if (json.TryGetPropertyIgnoreCase("logging", out var loggingElement))
            {
                if (loggingElement.TryGetPropertyIgnoreCase("console", out var consoleElement) &&
                    consoleElement.ValueKind == JsonValueKind.False)
                {
                    qaseConfig.Logging.Console = false;
                }

                if (loggingElement.TryGetPropertyIgnoreCase("file", out var fileElement) &&
                    (fileElement.ValueKind == JsonValueKind.True || fileElement.ValueKind == JsonValueKind.False))
                {
                    qaseConfig.Logging.File = fileElement.ValueKind == JsonValueKind.True;
                    _fileLoggingConfigured = true;
                }
            }
        }

        /// <summary>
        /// Gets external link from separate environment variables or returns default value
        /// </summary>
        /// <param name="defaultValue">Default value</param>
        /// <returns>External link configuration or default</returns>
        private static TestOpsExternalLinkType? GetExternalLinkFromSeparateEnvVars(TestOpsExternalLinkType? defaultValue)
        {
            var typeValue = Environment.GetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK_TYPE");
            var urlValue = Environment.GetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK_URL");
            
            if (string.IsNullOrEmpty(typeValue) || string.IsNullOrEmpty(urlValue))
            {
                return defaultValue;
            }
            
            try
            {
                if (Enum.TryParse<ExternalLinkType>(typeValue, true, out var type))
                {
                    return new TestOpsExternalLinkType
                    {
                        Type = type,
                        Link = urlValue
                    };
                }
            }
            catch
            {
                // Ignore parsing errors
            }
            
            return defaultValue;
        }

        /// <summary>
        /// Gets external link from environment variable or returns default value
        /// </summary>
        /// <param name="key">Environment variable name</param>
        /// <param name="defaultValue">Default value</param>
        /// <returns>External link configuration or default</returns>
        private static TestOpsExternalLinkType? GetExternalLinkEnv(string key, TestOpsExternalLinkType? defaultValue)
        {
            var value = GetEnv(key, null);
            if (value == null) return defaultValue;
            
            try
            {
                var parts = value.Split('|');
                if (parts.Length == 2)
                {
                    var typeStr = parts[0].Trim();
                    var link = parts[1].Trim();
                    
                    if (Enum.TryParse<ExternalLinkType>(typeStr, true, out var type))
                    {
                        return new TestOpsExternalLinkType
                        {
                            Type = type,
                            Link = link
                        };
                    }
                }
            }
            catch
            {
                // Ignore parsing errors
            }
            
            return defaultValue;
        }

        /// <summary>
        /// Parses external link configuration from JSON element
        /// </summary>
        /// <param name="jsonElement">JSON element containing external link configuration</param>
        /// <returns>External link configuration or null</returns>
        private static TestOpsExternalLinkType? ParseExternalLinkFromJson(JsonElement jsonElement)
        {
            try
            {
                if (jsonElement.TryGetPropertyIgnoreCase("type", out var typeElement) &&
                    jsonElement.TryGetPropertyIgnoreCase("link", out var linkElement) &&
                    typeElement.ValueKind == JsonValueKind.String &&
                    linkElement.ValueKind == JsonValueKind.String)
                {
                    var typeStr = typeElement.GetString();
                    var link = linkElement.GetString();
                    
                    if (!string.IsNullOrEmpty(typeStr) && !string.IsNullOrEmpty(link))
                    {
                        if (Enum.TryParse<ExternalLinkType>(typeStr, true, out var type))
                        {
                            return new TestOpsExternalLinkType
                            {
                                Type = type,
                                Link = link
                            };
                        }
                    }
                }
            }
            catch
            {
                // Ignore parsing errors
            }
            
            return null;
        }

        /// <summary>
        /// Creates a configuration instance
        /// </summary>
        /// <returns>Configuration instance</returns>
        public static QaseConfig Create()
        {
            return LoadConfig();
        }

        // Keys are matched ignoring case because hand-written configs drift ("testOps", "Mode");
        // an exact match still wins when two keys differ only by case.
        private static bool TryGetPropertyIgnoreCase(this JsonElement element, string name, out JsonElement value)
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                value = default;
                return false;
            }

            if (element.TryGetProperty(name, out value))
            {
                return true;
            }

            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }

            value = default;
            return false;
        }
    }
}

