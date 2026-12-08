# Qase C# Examples

Example projects demonstrating all Qase TestOps reporter capabilities for xUnit, xUnit v3, NUnit, MSTest and Reqnroll frameworks.

## Example Categories

Each code-first example project (xUnit, xUnit v3, NUnit, MSTest) contains the following test files:

| File | Description |
|------|-------------|
| `AttributeTests.cs` | All reporter attributes: `[QaseIds]`, `[Title]`, `[Fields]`, `[Suites]`, `[Ignore]`, class-level attributes |
| `MetadataTests.cs` | `Metadata.Comment()` for adding contextual comments to test results |
| `StepTests.cs` | Basic steps, nested steps, steps with custom `[Title]`, mixed-status steps |
| `AttachmentTests.cs` | Single file, multiple files, byte array, step-level attachments |
| `ParameterizedTests.cs` | Data-driven tests (xUnit: `Theory`/`InlineData`/`MemberData`, NUnit: `TestCase`/`Values`/`Range`, MSTest: `DataRow`/`DynamicData`) |
| `CombinedTests.cs` | End-to-end scenarios combining steps, attachments, comments, and attributes |

## Available Projects

### xUnit Examples

**Location**: [`xUnitExamples/`](xUnitExamples/)

```bash
cd xUnitExamples
dotnet test
```

For details, see [xUnitExamples/README.md](xUnitExamples/README.md).

### xUnit v3 Examples

**Location**: [`xUnitV3Examples/`](xUnitV3Examples/)

```bash
cd xUnitV3Examples
dotnet test
```

For details, see [xUnitV3Examples/README.md](xUnitV3Examples/README.md).

> **Note:** xUnit v3 requires Microsoft Testing Platform v2 (MTP). The example project's `.csproj` includes `OutputType=Exe` and `TestingPlatformDotnetTestSupport=true` as required by MTP v2.

### NUnit Examples

**Location**: [`NUnitExamples/`](NUnitExamples/)

```bash
cd NUnitExamples
dotnet test
```

For details, see [NUnitExamples/README.md](NUnitExamples/README.md).

### MSTest Examples

**Location**: [`MSTestExamples/`](MSTestExamples/)

```bash
cd MSTestExamples
dotnet test --project MSTestExamples.csproj
```

With the .NET 10 SDK or later, MTP projects are run with `dotnet test --project`. For details, see [MSTestExamples/README.md](MSTestExamples/README.md).

### Reqnroll Examples

**Location**: [`ReqnrollExamples/`](ReqnrollExamples/)

```bash
cd ReqnrollExamples
dotnet test
```

For details, see [ReqnrollExamples/README.md](ReqnrollExamples/README.md).

## Configuration

Each project has a `qase.config.json` file that is copied to the build output. Fill in your Qase API token and project code, or set them with the `QASE_TESTOPS_API_TOKEN` and `QASE_TESTOPS_PROJECT` environment variables:

```json
{
  "mode": "testops",
  "fallback": "report",
  "testops": {
    "api": {
      "token": "<your_token_here>",
      "host": "qase.io"
    },
    "project": "<your_project_code>",
    "run": {
      "title": "Example Run",
      "complete": true
    }
  }
}
```

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) or higher
- Qase TestOps account with API token

## Additional Resources

- [Qase C# Documentation](https://github.com/qase-tms/qase-csharp)
- [Qase API Documentation](https://developers.qase.io/)
- [xUnit Documentation](https://xunit.net/)
- [NUnit Documentation](https://docs.nunit.org/)
- [xUnit v3 Documentation](https://xunit.net/docs/getting-started/v3/getting-started)
- [MSTest Documentation](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-mstest-intro)
