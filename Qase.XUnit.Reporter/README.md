# Qase TestOps xUnit Reporter

[![License](https://img.shields.io/badge/license-Apache%202.0-blue.svg)](../LICENSE) [![NuGet Downloads](https://img.shields.io/nuget/dt/Qase.XUnit.Reporter)](https://www.nuget.org/packages/Qase.XUnit.Reporter/)

Publish your test results easily and effectively with Qase TestOps.

## Installation

```bash
dotnet add package Qase.XUnit.Reporter
```

Or add directly to your `.csproj` file:

```xml
<PackageReference Include="Qase.XUnit.Reporter" Version="2.5.0" />
```

## Features

- Automatic test case generation from xUnit tests
- Link automated tests to existing Qase test cases using `[QaseIds]` attribute
- Report test results to Qase TestOps (sent in batches during the run and at its end)
- Support for test steps using `[Step]` attribute
- Attach files and screenshots to test results
- Capture test metadata (title, fields, suites)
- Parametrized test support with `[Theory]` and `[InlineData]`
- Flexible configuration via `qase.config.json` or environment variables

## Quick Start

### 1. Configure the Reporter

Create a `qase.config.json` file in your test project and copy it to the build output (the reporter reads it from the working directory of the test process):

```json
{
  "mode": "testops",
  "testops": {
    "api": {
      "token": "<your-api-token>",
      "host": "qase.io"
    },
    "project": "<your-project-code>"
  }
}
```

If your workspace is on the EU cluster (you open Qase at `app-eu.qase.io`), set `host` to `eu.qase.io`. The default, `qase.io`, is the US cluster.

### 2. Add Qase Attributes to Your Tests

```csharp
using Xunit;
using Qase.Csharp.Commons.Attributes;

public class ExampleTests
{
    [Fact]
    [QaseIds(1)]
    [Title("Example Test")]
    public void SimpleTest()
    {
        Assert.True(true);
    }
}
```

### 3. Run Your Tests

Execute your tests using the dotnet CLI:

```bash
dotnet test
```

View your results at: `https://app.qase.io/run/PROJECT_CODE`

## Documentation

| Document | Description | Link |
|----------|-------------|------|
| Usage Guide | Comprehensive guide to using all reporter features | [docs/usage.md](docs/usage.md) |
| Attachments | How to attach files and screenshots to test results | [docs/ATTACHMENTS.md](docs/ATTACHMENTS.md) |
| Test Steps | How to add structured steps to your tests | [docs/STEPS.md](docs/STEPS.md) |
| Configuration Reference | Complete configuration options for Qase reporters | [Qase.Csharp.Commons](../Qase.Csharp.Commons/README.md#configuration) |

## Test Result Statuses

| xUnit Status | Qase Status | Description |
|--------------|-------------|-------------|
| Passed | Passed | Test assertions succeeded |
| Failed | Failed | Test assertion failed (Assert.Equal, Assert.True, etc.) |
| Failed | Invalid | Test threw an exception that is not an assertion (for example `NullReferenceException`) |
| Skipped | Skipped | Test was skipped via `[Fact(Skip = "reason")]` or conditional skip |

## Running Only the Tests of a Test Plan

With `testops.plan.id` set, only the tests linked to a case of that plan run; see
[Running from a test plan](../Qase.Csharp.Commons/README.md#running-from-a-test-plan). The package does
this by adding `[assembly: TestFramework]` with its `QaseTestFramework`, the default xUnit framework plus
the plan filter, to your test project.

A project can have only one test framework. If yours already sets one, the build fails with
`CS0579: Duplicate 'Xunit.TestFramework' attribute`. Turn the automatic registration off:

```xml
<PropertyGroup>
  <QaseXUnitPlanFilter>false</QaseXUnitPlanFilter>
</PropertyGroup>
```

To keep plan selection, derive your framework from `QaseTestFramework`:

```csharp
[assembly: TestFramework("MyTests.MyTestFramework", "MyTests")]

public class MyTestFramework : Qase.XUnit.Reporter.QaseTestFramework
{
    public MyTestFramework(IMessageSink messageSink) : base(messageSink) { }
}
```

## Requirements

- **xUnit**: Version 2.6.6 or higher is required.
- **.NET**: Version 6.0 or higher is required.

For further assistance, please refer to the [Qase Authentication Documentation](https://developers.qase.io/#authentication).
