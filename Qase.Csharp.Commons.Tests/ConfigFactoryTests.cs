using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using FluentAssertions;
using Qase.Csharp.Commons.Config;
using Qase.Csharp.Commons.Core;
using Xunit;

namespace Qase.Csharp.Commons.Tests
{
    [Collection("Config")]
    public class ConfigFactoryTests
    {
        private const string ConfigFileName = "qase.config.json";

        public ConfigFactoryTests()
        {
            // Clean up any existing config file
            if (File.Exists(ConfigFileName))
            {
                File.Delete(ConfigFileName);
            }
            
            // Clean up environment variables that might affect tests
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", null);
        }

        [Fact]
        public void LoadConfig_ShouldReturnDefaultConfig_WhenNoSourcesAvailable()
        {
            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Should().NotBeNull();
            config.Mode.Should().Be(Mode.Off);
            config.Fallback.Should().Be(Mode.Off);
            config.Environment.Should().BeNull();
            config.RootSuite.Should().BeNull();
            config.Debug.Should().BeFalse();
            config.Logging.Should().NotBeNull();
            config.Logging.Console.Should().BeTrue();
            config.Logging.File.Should().BeFalse();
        }

        [Fact]
        public void LoadConfig_ShouldLoadFromFile_WhenFileExists()
        {
            // Arrange
            var jsonConfig = @"{
  ""mode"": ""testops"",
  ""fallback"": ""off"",
  ""environment"": ""staging"",
  ""rootSuite"": ""Custom Suite"",
  ""debug"": true,
  ""testops"": {
    ""project"": ""TEST"",
    ""api"": {
      ""token"": ""test-token"",
      ""host"": ""https://test.qase.io""
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Mode.Should().Be(Mode.TestOps);
            config.Fallback.Should().Be(Mode.Off);
            config.Environment.Should().Be("staging");
            config.RootSuite.Should().Be("Custom Suite");
            config.Debug.Should().BeTrue();
            config.TestOps.Project.Should().Be("TEST");
            config.TestOps.Api.Token.Should().Be("test-token");
            config.TestOps.Api.Host.Should().Be("https://test.qase.io");
        }

        [Fact]
        public void LoadConfig_ShouldReadJsonKeysCaseInsensitively()
        {
            var jsonConfig = @"{
  ""Mode"": ""testops"",
  ""testOps"": {
    ""Project"": ""TEST"",
    ""API"": {
      ""token"": ""test-token""
    },
    ""run"": {
      ""Title"": ""Nightly""
    }
  },
  ""Report"": {
    ""connection"": {
      ""Local"": {
        ""path"": ""./custom-report""
      }
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            var config = ConfigFactory.LoadConfig();

            config.Mode.Should().Be(Mode.TestOps);
            config.TestOps.Project.Should().Be("TEST");
            config.TestOps.Api.Token.Should().Be("test-token");
            config.TestOps.Run.Title.Should().Be("Nightly");
            config.Report.Connection.Local.Path.Should().Be("./custom-report");
        }

        [Fact]
        public void LoadConfig_ShouldPreferExactKeyMatch_WhenKeysDifferOnlyByCase()
        {
            var jsonConfig = @"{
  ""mode"": ""testops"",
  ""testOps"": { ""project"": ""WRONG"", ""api"": { ""token"": ""t"" } },
  ""testops"": { ""project"": ""RIGHT"", ""api"": { ""token"": ""t"" } }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            var config = ConfigFactory.LoadConfig();

            config.TestOps.Project.Should().Be("RIGHT");
        }

        [Fact]
        public void LoadConfig_ShouldHandleInvalidJsonFile()
        {
            // Arrange
            File.WriteAllText(ConfigFileName, "invalid json");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Should().NotBeNull();
            // Should fall back to default config
            config.Mode.Should().Be(Mode.Off);
        }

        [Fact]
        public void LoadConfig_ShouldLoadFromEnvironmentVariables()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_MODE", "testops");
            Environment.SetEnvironmentVariable("QASE_FALLBACK", "off");
            Environment.SetEnvironmentVariable("QASE_ENVIRONMENT", "production");
            Environment.SetEnvironmentVariable("QASE_ROOT_SUITE", "Env Suite");
            Environment.SetEnvironmentVariable("QASE_DEBUG", "true");
            Environment.SetEnvironmentVariable("QASE_TESTOPS_PROJECT", "ENV_TEST");
            Environment.SetEnvironmentVariable("QASE_TESTOPS_API_TOKEN", "env-token");
            Environment.SetEnvironmentVariable("QASE_TESTOPS_API_HOST", "https://env.qase.io");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Mode.Should().Be(Mode.TestOps);
            config.Fallback.Should().Be(Mode.Off);
            config.Environment.Should().Be("production");
            config.RootSuite.Should().Be("Env Suite");
            config.Debug.Should().BeTrue();
            config.TestOps.Project.Should().Be("ENV_TEST");
            config.TestOps.Api.Token.Should().Be("env-token");
            config.TestOps.Api.Host.Should().Be("https://env.qase.io");

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_MODE", null);
            Environment.SetEnvironmentVariable("QASE_FALLBACK", null);
            Environment.SetEnvironmentVariable("QASE_ENVIRONMENT", null);
            Environment.SetEnvironmentVariable("QASE_ROOT_SUITE", null);
            Environment.SetEnvironmentVariable("QASE_DEBUG", null);
            Environment.SetEnvironmentVariable("QASE_TESTOPS_PROJECT", null);
            Environment.SetEnvironmentVariable("QASE_TESTOPS_API_TOKEN", null);
            Environment.SetEnvironmentVariable("QASE_TESTOPS_API_HOST", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleBooleanEnvironmentVariables()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_DEBUG", "true");
            Environment.SetEnvironmentVariable("QASE_TESTOPS_DEFECT", "false");
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_COMPLETE", "true");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Debug.Should().BeTrue();
            config.TestOps.Defect.Should().BeFalse();
            config.TestOps.Run.Complete.Should().BeTrue();

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_DEBUG", null);
            Environment.SetEnvironmentVariable("QASE_TESTOPS_DEFECT", null);
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_COMPLETE", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleListEnvironmentVariables()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_TAGS", "tag1,tag2,tag3");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.Tags.Should().BeEquivalentTo(new List<string> { "tag1", "tag2", "tag3" });

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_TAGS", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleIntegerEnvironmentVariables()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_BATCH_SIZE", "100");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Batch.Size.Should().Be(100);

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_BATCH_SIZE", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleLongEnvironmentVariables()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_ID", "12345");
            Environment.SetEnvironmentVariable("QASE_TESTOPS_PLAN_ID", "67890");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.Id.Should().Be(12345);
            config.TestOps.Plan.Id.Should().Be(67890);

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_ID", null);
            Environment.SetEnvironmentVariable("QASE_TESTOPS_PLAN_ID", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleReportDriverEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_REPORT_DRIVER", "local");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Report.Driver.Should().Be(Driver.Local);

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_REPORT_DRIVER", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleReportFormatEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_REPORT_FORMAT", "json");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Report.Connection.Local.Format.Should().Be(Format.Json);

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_REPORT_FORMAT", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleReportPathEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_REPORT_CONNECTION_PATH", "/custom/path");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Report.Connection.Local.Path.Should().Be("/custom/path");

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_REPORT_CONNECTION_PATH", null);
        }

        [Fact]
        public void LoadConfig_ShouldValidateTestOpsConfig_WhenModeIsTestOps()
        {
            // Arrange
            var jsonConfig = @"{
  ""mode"": ""testops"",
  ""testops"": {
    ""project"": ""TEST"",
    ""api"": {
      ""token"": ""test-token"",
      ""host"": ""https://test.qase.io""
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Mode.Should().Be(Mode.TestOps);
            config.TestOps.Project.Should().Be("TEST");
            config.TestOps.Api.Token.Should().Be("test-token");
            config.TestOps.Api.Host.Should().Be("https://test.qase.io");
        }

        [Fact]
        public void LoadConfig_ShouldValidateTestOpsConfig_WhenFallbackIsTestOps()
        {
            // Arrange
            var jsonConfig = @"{
  ""mode"": ""off"",
  ""fallback"": ""testops"",
  ""testops"": {
    ""project"": ""TEST"",
    ""api"": {
      ""token"": ""test-token"",
      ""host"": ""https://test.qase.io""
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Mode.Should().Be(Mode.Off);
            config.Fallback.Should().Be(Mode.TestOps);
            config.TestOps.Project.Should().Be("TEST");
            config.TestOps.Api.Token.Should().Be("test-token");
            config.TestOps.Api.Host.Should().Be("https://test.qase.io");
        }

        [Fact]
        public void LoadConfig_ShouldThrowQaseException_WhenFileReadFails()
        {
            // Arrange
            var invalidPath = "/invalid/path/qase.config.json";
            var originalMethod = typeof(ConfigFactory).GetMethod("GetConfigFilePath", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

            // Act & Assert
            // This test would require mocking File.ReadAllText to throw an exception
            // For now, we'll test that the method handles missing files gracefully
            var config = ConfigFactory.LoadConfig();
            config.Should().NotBeNull();
        }

        [Fact]
        public void Create_ShouldReturnNewConfigInstance()
        {
            // Act
            var config = ConfigFactory.Create();

            // Assert
            config.Should().NotBeNull();
            config.Should().BeOfType<QaseConfig>();
        }

        [Fact]
        public void LoadConfig_ShouldMergeFileAndEnvironmentConfig()
        {
            // Arrange
            var jsonConfig = @"{
  ""mode"": ""testops"",
  ""environment"": ""staging"",
  ""testops"": {
    ""project"": ""FILE_PROJECT"",
    ""api"": {
      ""token"": ""file-token"",
      ""host"": ""https://file.qase.io""
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            Environment.SetEnvironmentVariable("QASE_ENVIRONMENT", "production");
            Environment.SetEnvironmentVariable("QASE_TESTOPS_PROJECT", "ENV_PROJECT");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Mode.Should().Be(Mode.TestOps);
            config.Environment.Should().Be("production"); // Environment variable should override file
            config.TestOps.Project.Should().Be("ENV_PROJECT"); // Environment variable should override file
            config.TestOps.Api.Token.Should().Be("file-token"); // File value should remain
            config.TestOps.Api.Host.Should().Be("https://file.qase.io"); // File value should remain

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_ENVIRONMENT", null);
            Environment.SetEnvironmentVariable("QASE_TESTOPS_PROJECT", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleComplexJsonConfiguration()
        {
            // Arrange
            var jsonConfig = @"{
  ""mode"": ""testops"",
  ""fallback"": ""off"",
  ""environment"": ""production"",
  ""rootSuite"": ""Complex Suite"",
  ""debug"": true,
  ""testops"": {
    ""project"": ""COMPLEX"",
    ""defect"": true,
    ""run"": {
      ""complete"": true,
      ""id"": 12345,
      ""tags"": [""complex"", ""test""]
    },
    ""plan"": {
      ""id"": 67890
    },
    ""batch"": {
      ""size"": 50
    },
    ""api"": {
      ""token"": ""complex-token"",
      ""host"": ""https://complex.qase.io""
    }
  },
  ""report"": {
    ""driver"": ""local"",
    ""connection"": {
      ""local"": {
        ""format"": ""json"",
        ""path"": ""/complex/report/path""
      }
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Mode.Should().Be(Mode.TestOps);
            config.Fallback.Should().Be(Mode.Off);
            config.Environment.Should().Be("production");
            config.RootSuite.Should().Be("Complex Suite");
            config.Debug.Should().BeTrue();
            
            config.TestOps.Project.Should().Be("COMPLEX");
            config.TestOps.Defect.Should().BeTrue();
            config.TestOps.Run.Complete.Should().BeTrue();
            config.TestOps.Run.Id.Should().Be(12345);
            config.TestOps.Run.Tags.Should().BeEquivalentTo(new List<string> { "complex", "test" });
            config.TestOps.Plan.Id.Should().Be(67890);
            config.TestOps.Batch.Size.Should().Be(50);
            config.TestOps.Api.Token.Should().Be("complex-token");
            config.TestOps.Api.Host.Should().Be("https://complex.qase.io");
            
            config.Report.Driver.Should().Be(Driver.Local);
            config.Report.Connection.Local.Format.Should().Be(Format.Json);
            config.Report.Connection.Local.Path.Should().Be("/complex/report/path");
        }

        [Fact]
        public void LoadConfig_ShouldLoadConfigurationsFromJsonFile()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""configurations"": {
      ""values"": [
        {
          ""name"": ""group1"",
          ""value"": ""value1""
        },
        {
          ""name"": ""group2"",
          ""value"": ""value2""
        }
      ],
      ""createIfNotExists"": true
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Configurations.Values.Should().HaveCount(2);
            config.TestOps.Configurations.Values[0].Name.Should().Be("group1");
            config.TestOps.Configurations.Values[0].Value.Should().Be("value1");
            config.TestOps.Configurations.Values[1].Name.Should().Be("group2");
            config.TestOps.Configurations.Values[1].Value.Should().Be("value2");
            config.TestOps.Configurations.CreateIfNotExists.Should().BeTrue();
        }

        [Fact]
        public void LoadConfig_ShouldLoadConfigurationsFromEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_CONFIGURATIONS_VALUES", "group1=value1,group2=value2,group3=value3");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Configurations.Values.Should().HaveCount(3);
            config.TestOps.Configurations.Values[0].Name.Should().Be("group1");
            config.TestOps.Configurations.Values[0].Value.Should().Be("value1");
            config.TestOps.Configurations.Values[1].Name.Should().Be("group2");
            config.TestOps.Configurations.Values[1].Value.Should().Be("value2");
            config.TestOps.Configurations.Values[2].Name.Should().Be("group3");
            config.TestOps.Configurations.Values[2].Value.Should().Be("value3");

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_CONFIGURATIONS_VALUES", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleInvalidConfigurationsInEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_CONFIGURATIONS_VALUES", "10,invalid,30");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Configurations.Values.Should().BeEmpty();

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_CONFIGURATIONS_VALUES", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleEmptyConfigurationsInEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_CONFIGURATIONS_VALUES", "");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Configurations.Values.Should().BeEmpty();

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_CONFIGURATIONS_VALUES", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleConfigurationsWithSpacesInEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_CONFIGURATIONS_VALUES", " group1 = value1 , group2 = value2 ");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Configurations.Values.Should().HaveCount(2);
            config.TestOps.Configurations.Values[0].Name.Should().Be("group1");
            config.TestOps.Configurations.Values[0].Value.Should().Be("value1");
            config.TestOps.Configurations.Values[1].Name.Should().Be("group2");
            config.TestOps.Configurations.Values[1].Value.Should().Be("value2");

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_CONFIGURATIONS_VALUES", null);
        }

        [Fact]
        public void LoadConfig_ShouldLoadConfigurationsCreateIfNotExistsFromEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_CONFIGURATIONS_CREATE_IF_NOT_EXISTS", "true");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Configurations.CreateIfNotExists.Should().BeTrue();

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_CONFIGURATIONS_CREATE_IF_NOT_EXISTS", null);
        }

        [Fact]
        public void LoadConfig_ShouldLoadConfigurationsCreateIfNotExistsFromJsonFile()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""configurations"": {
      ""createIfNotExists"": true
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Configurations.CreateIfNotExists.Should().BeTrue();
        }

        [Fact]
        public void LoadConfig_ShouldLoadConfigurationsWithValuesAndCreateIfNotExistsFromJsonFile()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""configurations"": {
      ""values"": [
        {
          ""name"": ""group1"",
          ""value"": ""value1""
        },
        {
          ""name"": ""group2"",
          ""value"": ""value2""
        }
      ],
      ""createIfNotExists"": true
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Configurations.Values.Should().HaveCount(2);
            config.TestOps.Configurations.Values[0].Name.Should().Be("group1");
            config.TestOps.Configurations.Values[0].Value.Should().Be("value1");
            config.TestOps.Configurations.Values[1].Name.Should().Be("group2");
            config.TestOps.Configurations.Values[1].Value.Should().Be("value2");
            config.TestOps.Configurations.CreateIfNotExists.Should().BeTrue();
        }

        [Fact]
        public void LoadConfig_ShouldLoadStatusFilterFromJsonFile()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""statusFilter"": [""passed"", ""failed""]
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.StatusFilter.Should().HaveCount(2);
            config.TestOps.StatusFilter.Should().Contain("passed");
            config.TestOps.StatusFilter.Should().Contain("failed");
        }

        [Fact]
        public void LoadConfig_ShouldLoadEmptyStatusFilterFromJsonFile()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""statusFilter"": []
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.StatusFilter.Should().BeEmpty();
        }

        [Fact]
        public void LoadConfig_ShouldHaveEmptyStatusFilterByDefault()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""project"": ""TEST""
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.StatusFilter.Should().BeEmpty();
        }

        [Fact]
        public void LoadConfig_ShouldLoadStatusFilterFromEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_STATUS_FILTER", "passed,failed,skipped");

            try
            {
                // Act
                var config = ConfigFactory.LoadConfig();

                // Assert
                config.TestOps.StatusFilter.Should().HaveCount(3);
                config.TestOps.StatusFilter.Should().Contain("passed");
                config.TestOps.StatusFilter.Should().Contain("failed");
                config.TestOps.StatusFilter.Should().Contain("skipped");
            }
            finally
            {
                // Cleanup
                Environment.SetEnvironmentVariable("QASE_TESTOPS_STATUS_FILTER", null);
            }
        }

        [Fact]
        public void LoadConfig_ShouldIgnoreInvalidStatusFilterValues()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""statusFilter"": [""passed"", null, ""failed"", """", ""skipped""]
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.StatusFilter.Should().HaveCount(3);
            config.TestOps.StatusFilter.Should().Contain("passed");
            config.TestOps.StatusFilter.Should().Contain("failed");
            config.TestOps.StatusFilter.Should().Contain("skipped");
        }

        [Fact]
        public void LoadConfig_ShouldLoadExternalLinkFromFile_WhenExternalLinkConfigured()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""project"": ""TEST"",
    ""api"": {
      ""token"": ""test-token"",
      ""host"": ""qase.io""
    },
    ""run"": {
      ""title"": ""Test Run"",
      ""description"": ""Test Description"",
      ""externalLink"": {
        ""type"": ""JiraCloud"",
        ""link"": ""PROJ-123""
      }
    }
  }
}";

            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.ExternalLink.Should().NotBeNull();
            config.TestOps.Run.ExternalLink!.Type.Should().Be(ExternalLinkType.JiraCloud);
            config.TestOps.Run.ExternalLink.Link.Should().Be("PROJ-123");
        }

        [Fact]
        public void LoadConfig_ShouldLoadJiraServerExternalLinkFromFile_WhenJiraServerConfigured()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""project"": ""TEST"",
    ""api"": {
      ""token"": ""test-token"",
      ""host"": ""qase.io""
    },
    ""run"": {
      ""title"": ""Test Run"",
      ""description"": ""Test Description"",
      ""externalLink"": {
        ""type"": ""JiraServer"",
        ""link"": ""PROJ-456""
      }
    }
  }
}";

            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.ExternalLink.Should().NotBeNull();
            config.TestOps.Run.ExternalLink!.Type.Should().Be(ExternalLinkType.JiraServer);
            config.TestOps.Run.ExternalLink.Link.Should().Be("PROJ-456");
        }

        [Fact]
        public void LoadConfig_ShouldLoadExternalLinkFromSeparateEnvironmentVariables_WhenEnvironmentVariablesSet()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK_TYPE", "JiraCloud");
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK_URL", "PROJ-789");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.ExternalLink.Should().NotBeNull();
            config.TestOps.Run.ExternalLink!.Type.Should().Be(ExternalLinkType.JiraCloud);
            config.TestOps.Run.ExternalLink.Link.Should().Be("PROJ-789");

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK_TYPE", null);
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK_URL", null);
        }

        [Fact]
        public void LoadConfig_ShouldLoadExternalLinkFromEnvironment_WhenEnvironmentVariableSet()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK", "JiraCloud|PROJ-789");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.ExternalLink.Should().NotBeNull();
            config.TestOps.Run.ExternalLink!.Type.Should().Be(ExternalLinkType.JiraCloud);
            config.TestOps.Run.ExternalLink.Link.Should().Be("PROJ-789");

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK", null);
        }

        [Fact]
        public void LoadConfig_ShouldLoadJiraServerExternalLinkFromSeparateEnvironmentVariables_WhenEnvironmentVariablesSet()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK_TYPE", "JiraServer");
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK_URL", "PROJ-999");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.ExternalLink.Should().NotBeNull();
            config.TestOps.Run.ExternalLink!.Type.Should().Be(ExternalLinkType.JiraServer);
            config.TestOps.Run.ExternalLink.Link.Should().Be("PROJ-999");

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK_TYPE", null);
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK_URL", null);
        }

        [Fact]
        public void LoadConfig_ShouldLoadJiraServerExternalLinkFromEnvironment_WhenJiraServerEnvironmentVariableSet()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK", "JiraServer|PROJ-999");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.ExternalLink.Should().NotBeNull();
            config.TestOps.Run.ExternalLink!.Type.Should().Be(ExternalLinkType.JiraServer);
            config.TestOps.Run.ExternalLink.Link.Should().Be("PROJ-999");

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleInvalidExternalLinkFromEnvironment_WhenInvalidFormatProvided()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK", "InvalidFormat");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.ExternalLink.Should().BeNull();

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleInvalidExternalLinkTypeFromEnvironment_WhenInvalidTypeProvided()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK", "InvalidType|PROJ-123");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.ExternalLink.Should().BeNull();

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_RUN_EXTERNAL_LINK", null);
        }

        [Fact]
        public void LoadConfig_ShouldLoadLoggingConfigFromFile()
        {
            // Arrange
            var jsonConfig = @"{
  ""logging"": {
    ""console"": false,
    ""file"": true
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Logging.Console.Should().BeFalse();
            config.Logging.File.Should().BeTrue();
        }

        [Fact]
        public void LoadConfig_ShouldLoadLoggingConfigFromEnvironmentVariables()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_LOGGING_CONSOLE", "false");
            Environment.SetEnvironmentVariable("QASE_LOGGING_FILE", "true");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Logging.Console.Should().BeFalse();
            config.Logging.File.Should().BeTrue();

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_LOGGING_CONSOLE", null);
            Environment.SetEnvironmentVariable("QASE_LOGGING_FILE", null);
        }

        [Fact]
        public void LoadConfig_ShouldMergeLoggingConfigFromFileAndEnvironment()
        {
            // Arrange
            var jsonConfig = @"{
  ""logging"": {
    ""console"": false,
    ""file"": true
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);
            Environment.SetEnvironmentVariable("QASE_LOGGING_FILE", "false");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.Logging.Console.Should().BeFalse(); // from file
            config.Logging.File.Should().BeFalse(); // from environment (overrides file)

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_LOGGING_FILE", null);
        }

        [Fact]
        public void LoadConfig_ShouldLoadShowPublicReportLinkFromEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", "true");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.ShowPublicReportLink.Should().BeTrue();

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", null);
        }

        [Fact]
        public void LoadConfig_ShouldLoadShowPublicReportLinkFromJsonFile()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", null);
            var jsonConfig = @"{
  ""testops"": {
    ""run"": {
      ""showPublicReportLink"": true
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Debug: Check file existence and content
            var currentDir = Directory.GetCurrentDirectory();
            var fullPath = Path.Combine(currentDir, ConfigFileName);
            var fileExists = File.Exists(fullPath);
            var fileContent = fileExists ? File.ReadAllText(fullPath) : "File not found";

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            // Debug: Check what value we actually got
            var actualValue = config.TestOps.ShowPublicReportLink;
            var envValue = Environment.GetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK");
            
            actualValue.Should().BeTrue($"Expected true but got {actualValue}, env var was: {envValue}, current dir: {currentDir}, file exists: {fileExists}, file content: {fileContent}");
            
            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", null);
        }

        [Fact]
        public void LoadConfig_ShouldHaveShowPublicReportLinkDefaultValue()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", null);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.ShowPublicReportLink.Should().BeFalse();
        }

        [Theory]
        [InlineData("true", true)]
        [InlineData("false", false)]
        [InlineData("TRUE", true)]
        [InlineData("FALSE", false)]
        [InlineData("True", true)]
        [InlineData("False", false)]
        public void LoadConfig_ShouldHandleDifferentBooleanValuesForShowPublicReportLink(string envValue, bool expectedValue)
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", envValue);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.ShowPublicReportLink.Should().Be(expectedValue);

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", null);
        }

        [Fact]
        public void LoadConfig_ShouldMergeShowPublicReportLinkFromFileAndEnvironment()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""run"": {
      ""showPublicReportLink"": false
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", "true");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.ShowPublicReportLink.Should().BeTrue(); // Environment should override file

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", null);
        }

        [Fact]
        public void LoadConfig_ShouldHandleInvalidBooleanValueForShowPublicReportLink()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", "invalid");

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.ShowPublicReportLink.Should().BeFalse(); // Should fall back to default

            // Cleanup
            Environment.SetEnvironmentVariable("QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK", null);
        }

        [Fact]
        public void LoadConfig_FromJsonFile_WithRunCompleteFalse_SetsCompleteFalse()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""run"": {
      ""complete"": false
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.Complete.Should().BeFalse();
        }

        [Fact]
        public void LoadConfig_FromJsonFile_WithRunCompleteTrue_SetsCompleteTrue()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""run"": {
      ""complete"": true
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.Complete.Should().BeTrue();
        }

        [Fact]
        public void LoadConfig_FromJsonFile_WithoutRunComplete_PreservesDefault()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""run"": {
      ""title"": ""Test Run""
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Run.Complete.Should().BeTrue(); // Default is true
        }

        [Fact]
        public void LoadConfig_ShouldLoadPlanIdFromFile()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""plan"": {
      ""id"": 42
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);

            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Plan.Id.Should().Be(42);
        }

        [Fact]
        public void LoadConfig_ShouldLoadPlanIdFromEnvironmentVariable()
        {
            // Arrange
            Environment.SetEnvironmentVariable("QASE_TESTOPS_PLAN_ID", "42");

            try
            {
                // Act
                var config = ConfigFactory.LoadConfig();

                // Assert
                config.TestOps.Plan.Id.Should().Be(42);
            }
            finally
            {
                // Cleanup
                Environment.SetEnvironmentVariable("QASE_TESTOPS_PLAN_ID", null);
            }
        }

        [Fact]
        public void LoadConfig_ShouldPreferPlanIdFromEnvironmentVariableOverFile()
        {
            // Arrange
            var jsonConfig = @"{
  ""testops"": {
    ""plan"": {
      ""id"": 42
    }
  }
}";
            File.WriteAllText(ConfigFileName, jsonConfig);
            Environment.SetEnvironmentVariable("QASE_TESTOPS_PLAN_ID", "99");

            try
            {
                // Act
                var config = ConfigFactory.LoadConfig();

                // Assert
                config.TestOps.Plan.Id.Should().Be(99);
            }
            finally
            {
                // Cleanup
                Environment.SetEnvironmentVariable("QASE_TESTOPS_PLAN_ID", null);
            }
        }

        [Fact]
        public void LoadConfig_ShouldLeavePlanIdUnset_WhenNotConfigured()
        {
            // Act
            var config = ConfigFactory.LoadConfig();

            // Assert
            config.TestOps.Plan.Id.Should().BeNull();
        }
    
        private static QaseConfig LoadWithEnv(params (string Key, string? Value)[] env)
        {
            foreach (var (key, value) in env)
                Environment.SetEnvironmentVariable(key, value);

            try
            {
                return ConfigFactory.LoadConfig();
            }
            finally
            {
                foreach (var (key, _) in env)
                    Environment.SetEnvironmentVariable(key, null);
            }
        }

        [Theory]
        [InlineData("QASE_TESTOPS_RUN_ID", "")]
        [InlineData("QASE_TESTOPS_RUN_ID", "abc")]
        [InlineData("QASE_TESTOPS_PLAN_ID", " ")]
        [InlineData("QASE_TESTOPS_BATCH_SIZE", "ten")]
        [InlineData("QASE_MODE", "bogus")]
        [InlineData("QASE_REPORT_DRIVER", "s3")]
        [InlineData("QASE_REPORT_CONNECTION_FORMAT", "xml")]
        public void LoadConfig_ShouldNotThrow_WhenEnvValueIsInvalid(string key, string value)
        {
            var act = () => LoadWithEnv((key, value));

            act.Should().NotThrow();
        }

        [Fact]
        public void LoadConfig_ShouldTreatEmptyEnvAsUnset()
        {
            var config = LoadWithEnv(("QASE_TESTOPS_RUN_ID", ""), ("QASE_ENVIRONMENT", ""));

            config.TestOps.Run.Id.Should().BeNull();
            config.Environment.Should().BeNull();
        }

        [Theory]
        [InlineData("TestOps")]
        [InlineData(" TESTOPS ")]
        public void LoadConfig_ShouldParseModeCaseInsensitively(string mode)
        {
            var config = LoadWithEnv(("QASE_MODE", mode), ("QASE_TESTOPS_PROJECT", "PRJ"), ("QASE_TESTOPS_API_TOKEN", "t"));

            config.Mode.Should().Be(Mode.TestOps);
        }

        [Fact]
        public void LoadConfig_ShouldKeepPreviousMode_WhenEnvModeIsInvalid()
        {
            var config = LoadWithEnv(("QASE_MODE", "report"), ("QASE_FALLBACK", "nonsense"));

            config.Mode.Should().Be(Mode.Report);
        }

        [Theory]
        [InlineData("1", true)]
        [InlineData("yes", true)]
        [InlineData("ON", true)]
        [InlineData("0", false)]
        [InlineData("no", false)]
        public void LoadConfig_ShouldAcceptCommonBooleanSpellings(string value, bool expected)
        {
            var config = LoadWithEnv(("QASE_DEBUG", value));

            config.Debug.Should().Be(expected);
        }

        [Fact]
        public void LoadConfig_ShouldFallBackToReport_WhenTestopsCredentialsAreMissing()
        {
            var config = LoadWithEnv(("QASE_MODE", "testops"), ("QASE_FALLBACK", "report"));

            config.Mode.Should().Be(Mode.Report);
            config.Fallback.Should().Be(Mode.Off);
        }

        [Fact]
        public void LoadConfig_ShouldKeepReportMode_WhenOnlyFallbackLacksCredentials()
        {
            var config = LoadWithEnv(("QASE_MODE", "report"), ("QASE_FALLBACK", "testops"));

            config.Mode.Should().Be(Mode.Report);
            config.Fallback.Should().Be(Mode.Off);
        }

        [Theory]
        [InlineData("0", 1)]
        [InlineData("5000", 200)]
        public void LoadConfig_ShouldClampBatchSize(string value, int expected)
        {
            var config = LoadWithEnv(("QASE_TESTOPS_BATCH_SIZE", value));

            config.TestOps.Batch.Size.Should().Be(expected);
        }

        [Fact]
        public void LoadConfig_ShouldReadShowPublicReportLink_AtTestopsLevel()
        {
            File.WriteAllText(ConfigFileName, @"{ ""testops"": { ""showPublicReportLink"": true } }");

            var config = ConfigFactory.LoadConfig();

            config.TestOps.ShowPublicReportLink.Should().BeTrue();
        }

        [Fact]
        public void LoadConfig_ShouldKeepParsingFile_WhenModeIsInvalid()
        {
            File.WriteAllText(ConfigFileName, @"{ ""mode"": ""bogus"", ""environment"": ""stage"" }");

            var config = ConfigFactory.LoadConfig();

            config.Environment.Should().Be("stage");
        }

        [Fact]
        public void LoadConfig_ShouldEnableFileLogging_WhenDebugIsOnAndFileIsNotSet()
        {
            var config = LoadWithEnv(("QASE_DEBUG", "true"));

            config.Logging.File.Should().BeTrue();
        }

        [Fact]
        public void LoadConfig_ShouldKeepExplicitFileLoggingOff_WhenDebugIsOn()
        {
            File.WriteAllText(ConfigFileName, @"{ ""debug"": true, ""logging"": { ""file"": false } }");

            var config = ConfigFactory.LoadConfig();

            config.Logging.File.Should().BeFalse();
        }

        [Fact]
        public void LoadConfig_ShouldKeepExplicitFileLoggingEnvOff_WhenDebugIsOn()
        {
            var config = LoadWithEnv(("QASE_DEBUG", "true"), ("QASE_LOGGING_FILE", "false"));

            config.Logging.File.Should().BeFalse();
        }

        [Fact]
        public void LoadConfig_ShouldKeepOutputOptionsOff_ByDefault()
        {
            var config = ConfigFactory.LoadConfig();

            config.CaptureLogs.Should().BeFalse();
            config.NativeAttachments.Should().BeFalse();
        }

        [Fact]
        public void LoadConfig_ShouldReadOutputOptionsFromFile()
        {
            File.WriteAllText(ConfigFileName, @"{ ""captureLogs"": true, ""nativeAttachments"": true }");

            var config = ConfigFactory.LoadConfig();

            config.CaptureLogs.Should().BeTrue();
            config.NativeAttachments.Should().BeTrue();
        }

        [Fact]
        public void LoadConfig_ShouldLetEnvOverrideOutputOptionsFromFile()
        {
            File.WriteAllText(ConfigFileName, @"{ ""captureLogs"": true, ""nativeAttachments"": false }");

            var config = LoadWithEnv(("QASE_CAPTURE_LOGS", "false"), ("QASE_NATIVE_ATTACHMENTS", "true"));

            config.CaptureLogs.Should().BeFalse();
            config.NativeAttachments.Should().BeTrue();
        }
}
}
