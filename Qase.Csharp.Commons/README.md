# Qase C# Commons

[![License](https://img.shields.io/badge/license-Apache%202.0-blue.svg)](../LICENSE) [![NuGet Downloads](https://img.shields.io/nuget/dt/Qase.Csharp.Commons)](https://www.nuget.org/packages/Qase.Csharp.Commons/)

This module is an SDK for developing test reporters for Qase TestOps. It uses Qase.ApiClient.V1 and Qase.ApiClient.V2 as API clients.

## Used By

To report results from tests using a popular framework, use one of these reporters instead:

- [Qase.xUnit.Reporter](../Qase.XUnit.Reporter/README.md) - xUnit test framework integration
- [Qase.NUnit.Reporter](../Qase.NUnit.Reporter/README.md) - NUnit test framework integration
- [Qase.XUnit.V3.Reporter](../Qase.XUnit.V3.Reporter/README.md) - xUnit v3 test framework integration
- [Qase.MSTest.Reporter](../Qase.MSTest.Reporter/README.md) - MSTest test framework integration
- [Qase.Reqnroll.Reporter](../Qase.Reqnroll.Reporter/README.md) - Reqnroll (BDD) integration

You should only use this package directly if you're developing a custom reporter for a specialized test framework.

## Configuration

Qase C# Reporters can be configured in multiple ways:

* using a config file `qase.config.json`
* using environment variables

All configuration options are listed in the table below:

| Description                                                                                                                | Config file                | Environment variable            | Default value                           | Required | Possible values            |
|----------------------------------------------------------------------------------------------------------------------------|----------------------------|---------------------------------|-----------------------------------------|----------|----------------------------|
| **Common**                                                                                                                 |                            |                                 |                                         |          |                            |
| Mode of reporter                                                                                                           | `mode`                     | `QASE_MODE`                     | `off`                                   | No       | `testops`, `report`, `off` |
| Fallback mode of reporter                                                                                                  | `fallback`                 | `QASE_FALLBACK`                 | `off`                                   | No       | `testops`, `report`, `off` |
| Environment                                                                                                                | `environment`              | `QASE_ENVIRONMENT`              | undefined                               | No       | Any string                 |
| Root suite                                                                                                                 | `rootSuite`                | `QASE_ROOT_SUITE`               | undefined                               | No       | Any string                 |
| Enable debug logs                                                                                                          | `debug`                    | `QASE_DEBUG`                    | `False`                                 | No       | `True`, `False`            |
| Attach the test's stdout and stderr to its result (uploaded unmasked, see [Test output and framework attachments](#test-output-and-framework-attachments)) | `captureLogs`              | `QASE_CAPTURE_LOGS`             | `False`                                 | No       | `True`, `False`            |
| Upload files attached through the framework's own API (see [Test output and framework attachments](#test-output-and-framework-attachments)) | `nativeAttachments`        | `QASE_NATIVE_ATTACHMENTS`       | `False`                                 | No       | `True`, `False`            |
| **Logging configuration**                                                                                                   |                            |                                 |                                         |          |                            |
| Enable console output                                                                                                       | `logging.console`          | `QASE_LOGGING_CONSOLE`          | `True`                                  | No       | `True`, `False`            |
| Enable file output                                                                                                          | `logging.file`             | `QASE_LOGGING_FILE`             | `False` (True when debug=true)          | No       | `True`, `False`            |
| **Qase Report configuration**                                                                                              |                            |                                 |                                         |          |                            |
| Driver used for report mode                                                                                                | `report.driver`            | `QASE_REPORT_DRIVER`            | `local`                                 | No       | `local`                    |
| Path to save the report                                                                                                    | `report.connection.local.path`   | `QASE_REPORT_CONNECTION_PATH`   | `./build/qase-report`                   |          |                            |
| Local report format                                                                                                        | `report.connection.local.format` | `QASE_REPORT_CONNECTION_FORMAT` | `json`                                  |          | `json`                     |
| **Qase TestOps configuration**                                                                                             |                            |                                 |                                         |          |                            |
| Token for [API access](https://developers.qase.io/#authentication)                                                         | `testops.api.token`        | `QASE_TESTOPS_API_TOKEN`        | undefined                               | Yes      | Any string                 |
| Qase API host. `qase.io` is the US cluster; set `eu.qase.io` if your workspace is on the EU cluster (you open Qase at `app-eu.qase.io`). For enterprise users, specify address: `example.qase.io` | `testops.api.host`         | `QASE_TESTOPS_API_HOST`         | `qase.io`                               | Yes, on the EU cluster | Any string                 |
| Timeout of a single API request, in seconds                                                                                | `testops.api.timeout`      | `QASE_TESTOPS_API_TIMEOUT`      | `30`                                    | No       | Any positive integer       |
| Number of retries for a failed results upload                                                                              | `testops.api.retries`      | `QASE_TESTOPS_API_RETRIES`      | `3`                                     | No       | `0` or any positive integer |
| Base delay of the exponential retry backoff, in seconds                                                                    | `testops.api.retryBackoff` | `QASE_TESTOPS_API_RETRY_BACKOFF` | `1`                                     | No       | Any positive number        |
| Code of your project, which you can take from the URL: `https://app.qase.io/project/DEMOTR` - `DEMOTR` is the project code | `testops.project`          | `QASE_TESTOPS_PROJECT`          | undefined                               | Yes      | Any string                 |
| Qase test run ID                                                                                                           | `testops.run.id`           | `QASE_TESTOPS_RUN_ID`           | undefined                               | No       | Any integer                |
| Qase test run title                                                                                                        | `testops.run.title`        | `QASE_TESTOPS_RUN_TITLE`        | `Automated run <Current date and time>` in TestOps mode, `Test run` in report mode | No       | Any string                 |
| Qase test run description                                                                                                  | `testops.run.description`  | `QASE_TESTOPS_RUN_DESCRIPTION`  | `Automated run <Current date and time>` | No       | Any string                 |
| Qase test run complete                                                                                                     | `testops.run.complete`     | `QASE_TESTOPS_RUN_COMPLETE`     | `True`                                  |          | `True`, `False`            |
| Qase test run tags                                                                                                         | `testops.run.tags`         | `QASE_TESTOPS_RUN_TAGS`         | `[]`                                    | No       | Array of strings           |
| External link type for test run                                                                                            | `testops.run.externalLink.type` | `QASE_TESTOPS_RUN_EXTERNAL_LINK_TYPE` | None, don't add external link           | No       | `jiraCloud`, `jiraServer`  |
| External link URL for test run                                                                                             | `testops.run.externalLink.link` | `QASE_TESTOPS_RUN_EXTERNAL_LINK_URL` | None, don't add external link           | No       | Any string (e.g., "PROJ-1234") |
| External link type and URL in one variable (alternative to the two variables above) | — | `QASE_TESTOPS_RUN_EXTERNAL_LINK` | None, don't add external link | No | `<type>\|<url>`, e.g. `jiraCloud\|PROJ-1234` |
| Qase test plan ID                                                                                                          | `testops.plan.id`          | `QASE_TESTOPS_PLAN_ID`          | undefined                               | No       | Any integer                |
| Size of batch for sending test results                                                                                     | `testops.batch.size`       | `QASE_TESTOPS_BATCH_SIZE`       | `200`                                   | No       | `1`–`200`                  |
| Enable defects for failed test cases                                                                                       | `testops.defect`           | `QASE_TESTOPS_DEFECT`           | `False`                                 | No       | `True`, `False`            |
| Configuration values for test run                                                                                          | `testops.configurations.values` | `QASE_TESTOPS_CONFIGURATIONS_VALUES` | `[]`                                    | No       | Comma-separated key=value pairs |
| Whether to create configuration groups and values if they don't exist                                                      | `testops.configurations.createIfNotExists` | `QASE_TESTOPS_CONFIGURATIONS_CREATE_IF_NOT_EXISTS` | `False`                                 | No       | `True`, `False`            |
| Statuses to exclude from sending (TestOps mode only; results with a listed status are not sent) | `testops.statusFilter`                | `QASE_TESTOPS_STATUS_FILTER`     | None, all results are sent              | No       | Comma-separated list of statuses |
| Whether to show public report link after test run completion              | `testops.showPublicReportLink`                | `QASE_TESTOPS_SHOW_PUBLIC_REPORT_LINK`     | `False`                                 | No       | `True`, `False`            |
| Status mapping for test results               | `statusMapping`                       | `QASE_STATUS_MAPPING`            | None, don't map any statuses            | No       | JSON object or comma-separated key=value pairs |

### Where the configuration is read from

The reporter reads `qase.config.json` from the current working directory of the test
process. With `dotnet test` this is usually the build output folder (`bin/<Configuration>/<TFM>`),
not the project folder, so copy the file to the output:

```xml
<ItemGroup>
  <None Update="qase.config.json" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

Keys in `qase.config.json` are matched ignoring case (`testOps` and `testops` both work).
Environment variables override values from the file.

### Status filter

`testops.statusFilter` lists statuses to **exclude**: a result whose status is in the list is not
sent. For example, `["skipped"]` sends everything except skipped results. The filter is applied
after `statusMapping` and only in TestOps mode; report mode writes every result.

### Running tests in several processes

Each test process (a test project, or a CI shard) creates its own test run unless
`testops.run.id` is set. To collect several processes into one run, create the run beforehand,
pass its ID to every process and keep the run open:

```bash
export QASE_TESTOPS_RUN_ID=123
export QASE_TESTOPS_RUN_COMPLETE=false
```

With `run.complete` left at `true`, the first process to finish completes the run while the others
are still uploading. Complete the run once all processes have finished, for example with the
[complete run](https://developers.qase.io/reference/complete-run) API call.

In report mode, every process clears `results/` and `attachments/` in the report folder when it
starts, so give each process its own `report.connection.local.path`.

### Test output and framework attachments

Both options are off by default; with both off, results are the same as before.

With `captureLogs` (`QASE_CAPTURE_LOGS=true`), what a test wrote is attached to its result as
`stdout.log` and `stderr.log`. A test that wrote nothing gets no attachment.

With `nativeAttachments` (`QASE_NATIVE_ATTACHMENTS=true`), files a test attaches through its
framework's own API are uploaded as attachments of its result, next to the ones added with
`Qase.Attach(...)`. The reporter reads each file when the test finishes, so files the framework
deletes at the end of the run are still uploaded.

What each framework makes available:

| Reporter  | `captureLogs`: `stdout.log`                                  | `captureLogs`: `stderr.log` | `nativeAttachments`                                          |
|-----------|--------------------------------------------------------------|-----------------------------|--------------------------------------------------------------|
| NUnit     | `Console.Out`, `TestContext.Out`                             | `Console.Error`             | `TestContext.AddTestAttachment`                              |
| MSTest    | `Console.Out`, `TestContext.WriteLine`                       | `Console.Error`             | `TestContext.AddResultFile`                                  |
| xUnit v3  | `ITestOutputHelper`; with `[assembly: CaptureConsole]` also `Console.Out` and `Console.Error` | — | `TestContext.Current.AddAttachment`                          |
| xUnit v2  | `ITestOutputHelper` (xUnit v2 does not capture `Console`)    | —                           | — (xUnit v2 has no attachment API)                           |
| Reqnroll  | `IReqnrollOutputHelper.WriteLine`                            | —                           | `IReqnrollOutputHelper.AddAttachment`                        |

> [!WARNING]
> Captured output is uploaded to Qase as is; it is not masked. If your tests or the application
> under test print secrets such as API tokens, passwords, session cookies or personal data, they end
> up in Qase attachments, visible to everyone with access to the project. Keep secrets out of console
> output, or leave `captureLogs` off. The reporter logs a reminder when `captureLogs` is on in
> `testops` mode.

### Running from a test plan

Setting `testops.plan.id` in `testops` mode does two things:

- the test run is created from that test plan, so it is scoped to the plan's cases;
- every reporter runs only the tests linked to a case of the plan, through `[QaseIds]` or a
  Reqnroll `@QaseId:N` tag. Tests without a Qase ID do not run.

| Reporter | Tests not in the plan |
|---|---|
| NUnit | Removed before the run, Test Explorer included; needs NUnit 3.10 or later. Set the MSBuild property `QaseNUnitPlanFilter` to `false` to turn selection off |
| MSTest | Not run; needs MSTest 4.4 or later. Older versions run every test and the reporter says so. Test Explorer requests are not filtered |
| xUnit v2, xUnit v3 | Not run; the package registers its own xUnit test framework. A project that already has an `[assembly: TestFramework]` sets the MSBuild property `QaseXUnitPlanFilter` to `false`, see the reporter's README. xUnit v3 needs MSBuild 17.7 (.NET SDK 8) or later for the automatic registration |
| Reqnroll | Not run, through the mechanism of the runner underneath: NUnit, MSTest 4.4+ on Microsoft.Testing.Platform, xUnit v2 or xUnit v3 (C# projects). For xUnit, Reqnroll's own test framework is replaced by a Qase framework derived from it, so `BeforeTestRun`/`AfterTestRun` hooks keep working. Set the MSBuild property `QaseReqnrollPlanFilter` to `false` to turn selection off |

Selection is combined with your own `--filter`: a test runs only when it matches both. When the
plan cannot be read (for example, the token is wrong) or has no cases, every test runs and the
reporter says so in its output. When no test is linked to a plan case, nothing runs.

Creating the run from the plan is skipped when `testops.run.id` is set: an existing run is reused
as is. Test selection still applies.

### Retries and timeouts

Uploading test results is the one call worth retrying, and it is safe to retry
because every result carries an id that Qase uses to deduplicate a batch it has
already accepted.

A results upload is retried on a transport failure and on HTTP 408, 429 and 5xx,
with an exponential backoff of `retryBackoff × 2^(attempt-1)`. It is not retried
on 400, 401, 403, 404, 413, 422 or 507 — those fail identically on a second
attempt. When a 429 carries a `Retry-After` header, that value is used instead of
the computed backoff; Qase sends roughly 60 seconds, which a short backoff ladder
would not survive. `timeout` applies to each attempt, not to the chain as a whole.

Creating and completing a test run is not retried: those calls carry no
idempotency key, so a replay could create a second run. They still honour
`timeout`.

If a batch cannot be uploaded even after the retries, the reporter logs an error
naming how many results were lost and leaves the test run **open**. A completed
run over partial data looks trustworthy and is not.

### Example `qase.config.json` config

```json
{
  "mode": "testops",
  "fallback": "report",
  "debug": false,
  "environment": "local",
  "captureLogs": false,
  "nativeAttachments": false,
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
      "host": "qase.io",
      "timeout": 30,
      "retries": 3,
      "retryBackoff": 1
    },
    "run": {
      "title": "Regress run",
      "description": "Regress run description",
      "complete": true,
      "tags": ["tag1", "tag2"],
      "externalLink": {
        "type": "JiraCloud",
        "link": "PROJ-1234"
      }
    },
    "plan": {
      "id": 123
    },
    "defect": false,
    "showPublicReportLink": false,
    "project": "<project_code>",
    "batch": {
      "size": 100
    },
    "configurations": {
      "values": [
        {
          "name": "Browser",
          "value": "Chrome"
        },
        {
          "name": "Environment",
          "value": "Production"
        }
      ],
      "createIfNotExists": true
    },
    "statusFilter": ["skipped"]
  },
  "statusMapping": {
    "invalid": "failed",
    "skipped": "passed"
  }
}
```

## Logging Configuration

Control logging output with the `logging` option:

### Disable console output (only log to file):
```json
{
  "debug": true,
  "logging": {
    "console": false
  }
}
```

### Disable all logging:
```json
{
  "logging": {
    "console": false,
    "file": false
  }
}
```

### Environment variables:
- `QASE_LOGGING_CONSOLE` - enable/disable console output (default: true)
- `QASE_LOGGING_FILE` - enable/disable file output (default: false, true when debug=true)

**Note:** Log level is controlled by the `debug` parameter:
- `debug: true` - Debug level (detailed logs)
- `debug: false` - Information level (standard logs)
