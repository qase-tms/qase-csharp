# Qase xUnit v3 Reporter - Usage Guide

## Table of Contents

- [Installation](#installation)
- [Configuration](#configuration)
- [Project Setup](#project-setup)
- [Linking Test Cases](#linking-test-cases)
- [Test Metadata](#test-metadata)
- [Tags](#tags)
- [Test Steps](#test-steps)
- [Attachments](#attachments)
- [Parameters](#parameters)
- [Ignoring Tests](#ignoring-tests)
- [Comments](#comments)

## Installation

To install the Qase xUnit v3 Reporter, use the NuGet package manager:

### NuGet CLI

```bash
dotnet add package Qase.XUnit.V3.Reporter
```

### PackageReference

Add the following to your `.csproj` file:

```xml
<PackageReference Include="Qase.XUnit.V3.Reporter" Version="2.4.0" />
```

The `Qase.Csharp.Commons` package is included as a transitive dependency and provides the attributes and metadata APIs used throughout this guide.

## Configuration

The Qase xUnit v3 reporter can be configured using two methods:

1. **Configuration file**: `qase.config.json` in the working directory of the test process (usually the build output, so copy it there with `CopyToOutputDirectory`)
2. **Environment variables**: Override values from the configuration file

### Configuration File

Create a `qase.config.json` file with the following structure:

```json
{
  "mode": "testops",
  "fallback": "report",
  "debug": true,
  "environment": "local",
  "logging": {
    "console": true,
    "file": false
  },
  "report": {
    "driver": "local",
    "connection": {
      "local": {
        "path": "./build/qase-report",
        "format": "json"
      }
    }
  },
  "testops": {
    "api": {
      "token": "<token>",
      "host": "qase.io"
    },
    "run": {
      "title": "Regression Run",
      "description": "Description of the regression run",
      "complete": true
    },
    "plan": {
      "id": 123
    },
    "defect": false,
    "project": "<project_code>",
    "batch": {
      "size": 100
    }
  }
}
```

### Environment Variables

You can override configuration values using environment variables:

- `QASE_MODE` - Reporter mode (testops, report, off)
- `QASE_TESTOPS_API_TOKEN` - Your Qase API token
- `QASE_TESTOPS_API_HOST` - Qase API host: `qase.io` (US cluster, the default) or `eu.qase.io` (EU cluster)
- `QASE_TESTOPS_PROJECT` - Your Qase project code
- `QASE_TESTOPS_PLAN_ID` - ID of an existing test plan: the run is created from it, and only the tests linked to its cases run (see [Running from a test plan](../../Qase.Csharp.Commons/README.md#running-from-a-test-plan))

For the complete list of configuration options, see [Configuration Reference](../../Qase.Csharp.Commons/README.md#configuration).

## Project Setup

The Qase xUnit v3 reporter uses Microsoft Testing Platform (MTP) v2. Your test project requires specific settings in the `.csproj` file for the reporter to work.

### Required `.csproj` Settings

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <TestingPlatformDotnetTestSupport>true</TestingPlatformDotnetTestSupport>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="xunit.v3.mtp-v2" Version="3.2.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.1" />
    <PackageReference Include="Qase.XUnit.V3.Reporter" Version="2.4.0" />
  </ItemGroup>

  <ItemGroup>
    <Content Include="qase.config.json" Condition="Exists('qase.config.json')">
      <CopyToOutputDirectory>Always</CopyToOutputDirectory>
    </Content>
  </ItemGroup>

</Project>
```

| Property | Required | Description |
|----------|----------|-------------|
| `OutputType` | Yes | Must be `Exe` for xUnit v3 projects using MTP v2 |
| `TestingPlatformDotnetTestSupport` | Yes | Enables `dotnet test` integration with the MTP v2 runner |

> **Important:** Without these properties, the Qase reporter extension will not be registered and test results will not be reported.

> **Note:** The `xunit.v3` meta-package defaults to MTP v1. Use `xunit.v3.mtp-v2` for explicit MTP v2 support, which is required by the Qase reporter.

## Linking Test Cases

Use the `[QaseIds]` attribute to link your automated tests to existing test cases in Qase. This ensures a reliable binding even if you rename, move, or parameterize your tests.

### Single Test Case ID

```csharp
using Xunit;
using Qase.Csharp.Commons.Attributes;

public class LoginTests
{
    [Fact]
    [QaseIds(123)]
    public void UserCanLogin()
    {
        // Test implementation
    }
}
```

### Multiple Test Case IDs

```csharp
[Fact]
[QaseIds(123, 456, 789)]
public void UserCanLoginMultipleCases()
{
    // Test implementation
}
```

### Theory Tests with QaseIds

```csharp
[Theory]
[InlineData("user1", "password1")]
[InlineData("user2", "password2")]
[QaseIds(200)]
public void LoginWithDifferentUsers(string username, string password)
{
    // Test implementation
}
```

### Auto-Generation

If you don't specify `[QaseIds]`, the reporter will automatically generate test cases in Qase based on the namespace, class, method name and parameters. Subsequent runs will match the same test cases as long as names and paths remain unchanged.

## Test Metadata

Enhance your test cases with metadata using attributes.

### Title

Set a custom title for your test case:

```csharp
[Fact]
[Title("User can successfully log in with valid credentials")]
public void UserCanLogin()
{
    // Test implementation
}
```

### Fields

Add custom fields to your test case:

```csharp
[Fact]
[Fields("priority", "high")]
[Fields("component", "authentication")]
[Fields("severity", "critical")]
public void CriticalLoginTest()
{
    // Test implementation
}
```

### Suites

Organize test cases into suites:

```csharp
[Fact]
[Suites("API", "Authentication", "Login")]
public void TestInSuite()
{
    // Test implementation
}
```

### Tags

Assign tags to your test cases. Tags are used for categorization and filtering in Qase:

```csharp
[Fact]
[Tags("smoke", "auth")]
public void QuickLoginCheck()
{
    // Test implementation
}
```

Multiple `[Tags]` attributes can be combined:

```csharp
[Fact]
[Tags("smoke")]
[Tags("regression")]
public void LoginWithValidCredentials()
{
    // Test implementation
}
```

Tags support class-level application. Class and method tags are **merged** (not overwritten):

```csharp
[Tags("smoke")]
public class LoginTests
{
    [Fact]
    [Tags("regression")]
    public void LoginTest()
    {
        // This test will have tags: ["smoke", "regression"]
    }

    [Fact]
    public void LogoutTest()
    {
        // This test will have tags: ["smoke"]
    }
}
```

### Class-Level Attributes

Apply attributes at the class level to affect all tests in the class:

```csharp
using Xunit;
using Qase.Csharp.Commons.Attributes;

[Suites("API", "User Management")]
[Fields("component", "user-api")]
[Tags("smoke")]
public class UserApiTests
{
    [Fact]
    [Title("Create User with Valid Data")]
    public void CreateUser()
    {
        // Inherits Suites, Fields, and Tags from class level
    }

    [Fact]
    [Title("Delete User")]
    [Suites("API", "User Management", "Deletion")]
    public void DeleteUser()
    {
        // Overrides Suites, inherits Fields and Tags from class level
    }
}
```

### Combined Metadata Example

```csharp
[Fact]
[QaseIds(1001)]
[Title("Create User - Valid Data")]
[Fields("priority", "high")]
[Fields("component", "User API")]
[Suites("API", "User Management", "Creation")]
[Tags("smoke")]
public void CreateUser_WithValidData_ShouldSucceed()
{
    // Test implementation
    Assert.True(true);
}
```

## Test Steps

The Qase xUnit v3 reporter supports structured test steps using the `[Step]` attribute.

**Important**: You must add the `[Qase]` attribute to the test method to enable step tracking.

### Basic Steps

```csharp
using Xunit;
using Qase.Csharp.Commons.Attributes;

public class LoginTests
{
    [Fact]
    [Qase]
    public void UserCanLogin()
    {
        OpenLoginPage();
        EnterCredentials();
        ClickLoginButton();
        VerifyDashboard();
    }

    [Step]
    public void OpenLoginPage()
    {
        // Step implementation
    }

    [Step]
    public void EnterCredentials()
    {
        // Step implementation
    }

    [Step]
    public void ClickLoginButton()
    {
        // Step implementation
    }

    [Step]
    public void VerifyDashboard()
    {
        // Step implementation
    }
}
```

### Nested Steps

Steps can call other steps to create a hierarchy:

```csharp
[Fact]
[Qase]
public void ComplexUserWorkflow()
{
    LoginAsUser();
    PerformActions();
    Logout();
}

[Step]
public void LoginAsUser()
{
    OpenLoginPage();
    EnterCredentials();
    ClickLoginButton();
}

[Step]
public void OpenLoginPage()
{
    // Step implementation
}

[Step]
public void EnterCredentials()
{
    // Step implementation
}

[Step]
public void ClickLoginButton()
{
    // Step implementation
}

[Step]
public void PerformActions()
{
    // Step implementation
}

[Step]
public void Logout()
{
    // Step implementation
}
```

For more details, see [Test Steps Guide](STEPS.md).

## Attachments

Attach files, screenshots, and other content to your test results.

**Important**: You must add the `[Qase]` attribute to the test method to enable attachments.

### Attach a File by Path

```csharp
using Xunit;
using Qase.Csharp.Commons.Attributes;
using Qase.Csharp.Commons.Methods;

public class ReportTests
{
    [Fact]
    [Qase]
    public void TestWithAttachment()
    {
        // Test implementation
        Metadata.Attach("path/to/screenshot.png");
    }
}
```

### Attach Multiple Files

```csharp
[Fact]
[Qase]
public void TestWithMultipleAttachments()
{
    // Test implementation
    Metadata.Attach(new List<string>
    {
        "path/to/screenshot1.png",
        "path/to/screenshot2.png",
        "path/to/log.txt"
    });
}
```

### Attach Content from Byte Array

```csharp
using System.Text;
using Qase.Csharp.Commons.Methods;

[Fact]
[Qase]
public void TestWithByteArrayAttachment()
{
    // Generate or capture content
    byte[] logContent = Encoding.UTF8.GetBytes("Test execution log data");

    // Attach with a custom filename
    Metadata.Attach(logContent, "execution.log");
}
```

For more details, see [Attachments Guide](ATTACHMENTS.md).

## Parameters

xUnit v3 theory tests with parameters are automatically captured and reported to Qase.

### Theory with InlineData

```csharp
using Xunit;
using Qase.Csharp.Commons.Attributes;

public class CalculatorTests
{
    [Theory]
    [InlineData(2, 3, 5)]
    [InlineData(10, 20, 30)]
    [InlineData(-5, 5, 0)]
    [QaseIds(300)]
    [Title("Addition Test")]
    public void AdditionTest(int a, int b, int expected)
    {
        int result = a + b;
        Assert.Equal(expected, result);
    }
}
```

Each set of parameters creates a separate test result in Qase with the parameter values captured and displayed. This allows you to track results for each data variation independently.

### Theory with MemberData

```csharp
using Xunit;
using Qase.Csharp.Commons.Attributes;

public class DataDrivenTests
{
    public static IEnumerable<object[]> TestData =>
        new List<object[]>
        {
            new object[] { 1, 2, 3 },
            new object[] { 10, 20, 30 },
        };

    [Theory]
    [MemberData(nameof(TestData))]
    [QaseIds(301)]
    [Title("Data-Driven Addition Test")]
    public void AdditionFromMemberData(int a, int b, int expected)
    {
        Assert.Equal(expected, a + b);
    }
}
```

## Ignoring Tests

Use the `[Ignore]` attribute to exclude specific tests from being reported to Qase. The test will still execute normally, but results won't be sent to Qase.

```csharp
using Xunit;
using Qase.Csharp.Commons.Attributes;

public class ExampleTests
{
    [Fact]
    [Ignore]
    public void TestNotReportedToQase()
    {
        // This test runs but results are not sent to Qase
        Assert.True(true);
    }

    [Fact]
    public void NormalTest()
    {
        // This test is reported normally
        Assert.True(true);
    }
}
```

**Note**: The `[Ignore]` attribute is different from xUnit's `[Fact(Skip = "reason")]` or `[Theory(Skip = "reason")]` attributes. When you use xUnit's Skip parameter, the test is skipped by xUnit itself and reported to Qase with a "Skipped" status.

xUnit v3 also supports dynamic skipping with `Assert.Skip("reason")`, which allows you to skip a test at runtime based on conditions. Dynamically skipped tests are reported to Qase with a "Skipped" status.

## Comments

Add comments to your test results using the `Metadata.Comment()` method.

**Important**: You must add the `[Qase]` attribute to the test method to enable comments.

```csharp
using Xunit;
using Qase.Csharp.Commons.Attributes;
using Qase.Csharp.Commons.Methods;

public class CommentTests
{
    [Fact]
    [Qase]
    public void TestWithComment()
    {
        // Test implementation
        Metadata.Comment("This test verifies the login functionality");

        // Add more comments as needed
        Metadata.Comment("User logged in successfully");
    }
}
```

Comments appear in the test result details in Qase and are useful for adding context, debugging information, or execution notes.
