# Qase TestOps Reqnroll Reporter

[![License](https://img.shields.io/badge/license-Apache%202.0-blue.svg)](../LICENSE) [![NuGet Downloads](https://img.shields.io/nuget/dt/Qase.Reqnroll.Reporter)](https://www.nuget.org/packages/Qase.Reqnroll.Reporter/)

Publish your test results easily and effectively with Qase TestOps.

## Installation

```bash
dotnet add package Qase.Reqnroll.Reporter
```

Or add directly to your `.csproj` file:

```xml
<PackageReference Include="Qase.Reqnroll.Reporter" Version="2.5.0" />
```

The plugin is auto-discovered by Reqnroll. No additional configuration in `reqnroll.json` is needed.

## Features

- Automatic test case generation from Reqnroll scenarios
- Link scenarios to existing Qase test cases using `@QaseId` Gherkin tags
- Report test results to Qase TestOps (sent in batches during the run and at its end)
- Automatic step reporting from Given/When/Then steps
- Attach files and screenshots to test results
- Capture test metadata via tags (title, fields, suites)
- Scenario Outline parameter support
- Flexible configuration via `qase.config.json` or environment variables

## Quick Start

### 1. Configure the Reporter

Create a `qase.config.json` file in your test project and copy it to the build output (the reporter reads it from the working directory of the test process):

```json
{
  "mode": "testops",
  "testops": {
    "api": {
      "token": "YOUR_QASE_API_TOKEN",
      "host": "qase.io"
    },
    "project": "YOUR_PROJECT_CODE",
    "run": {
      "title": "Reqnroll Test Run",
      "complete": true
    }
  }
}
```

If your workspace is on the EU cluster (you open Qase at `app-eu.qase.io`), set `host` to `eu.qase.io`. The default, `qase.io`, is the US cluster.

### 2. Add Qase Tags to Your Scenarios

```gherkin
@QaseId:123
Scenario: User can login with valid credentials
  Given the user is on the login page
  When the user enters valid credentials
  Then the user should see the dashboard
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
| Test Steps | How automatic step reporting works | [docs/STEPS.md](docs/STEPS.md) |
| Configuration Reference | Complete configuration options for Qase reporters | [Qase.Csharp.Commons](../Qase.Csharp.Commons/README.md#configuration) |

## Available Tags

| Tag | Description | Example |
|-----|-------------|---------|
| `@QaseId:ID` | Link to Qase test case ID(s) | `@QaseId:123` or `@QaseId:123,456` |
| `@QaseTitle:Title` | Override test title (underscores become spaces) | `@QaseTitle:My_Test` |
| `@QaseFields:key:value` | Set custom field | `@QaseFields:severity:critical` |
| `@QaseSuite:Path` | Set suite hierarchy (backslash-separated) | `@QaseSuite:Auth\Login` |
| `@QaseTags:a,b` | Add Qase tags (comma-separated) | `@QaseTags:smoke,regression` |
| `@QaseIgnore` | Exclude from Qase reporting | `@QaseIgnore` |

All tag prefixes are case-insensitive.

## Test Result Statuses

| Reqnroll Status | Qase Status | Description |
|-----------------|-------------|-------------|
| OK | Passed | All steps executed successfully |
| TestError | Failed | A step definition failed an assertion |
| TestError | Invalid | A step definition threw an exception that is not an assertion |
| UndefinedStep | Invalid | A step has no matching step definition |
| BindingError | Invalid | A step definition binding is invalid |
| StepDefinitionPending | Skipped | A step definition is marked as pending |
| Skipped | Skipped | Scenario was skipped |

## Running Only the Scenarios of a Test Plan

With `testops.plan.id` set, only the scenarios tagged with a case of that plan (`@QaseId:N`) run; see
[Running from a test plan](../Qase.Csharp.Commons/README.md#running-from-a-test-plan). Nothing needs to be
added to the project: the package picks the mechanism of the runner it finds.

| Runner | How scenarios outside the plan are dropped |
|---|---|
| `Reqnroll.NUnit` | An assembly attribute removes them before the run; needs NUnit 3.10 or later |
| `Reqnroll.MsTest` | A Microsoft.Testing.Platform filter; needs MSTest 4.4 or later on the platform. On older MSTest every scenario runs and the reporter says so |
| `Reqnroll.xUnit`, `Reqnroll.xunit.v3` | Reqnroll's xUnit test framework is replaced, in the assembly hooks file Reqnroll generates, by a Qase framework derived from it. C# projects only |

To turn selection off, set the MSBuild property:

```xml
<PropertyGroup>
  <QaseReqnrollPlanFilter>false</QaseReqnrollPlanFilter>
</PropertyGroup>
```

## Requirements

- **Reqnroll**: Version 2.0.0 or higher is required.
- **.NET**: Version 6.0 or higher is required (or .NET Standard 2.0).

For further assistance, please refer to the [Qase Authentication Documentation](https://developers.qase.io/#authentication).
