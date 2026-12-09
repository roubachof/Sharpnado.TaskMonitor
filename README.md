# Sharpnado.TaskMonitor

![TaskMonitor](https://raw.githubusercontent.com/roubachof/Sharpnado.TaskMonitor/master/Docs/task-monitor.png)

`TaskMonitor` observes asynchronous operations without relying on `async void` or silently discarding a `Task`. It provides completion state, callbacks, cancellation handling, error reporting, and optional execution statistics.

[![NuGet](https://img.shields.io/nuget/v/Sharpnado.TaskMonitor.svg)](https://www.nuget.org/packages/Sharpnado.TaskMonitor/)

## Install

```shell
dotnet add package Sharpnado.TaskMonitor
```

| TaskMonitor | Supported target frameworks |
| --- | --- |
| 2.x | .NET 10 and .NET 11 |
| 1.1.0 | .NET 9 |
| 1.0.x | .NET Standard 2.0 |

.NET 9 consumers should remain on `Sharpnado.TaskMonitor` 1.1.0.

## Quick start

Instead of catching exceptions inside an `async void` method:

```csharp
public async void InitializeAsync()
{
    try
    {
        await InitializeMonkeyAsync();
    }
    catch (Exception exception)
    {
        Handle(exception);
    }
}
```

create a monitor:

```csharp
public void InitializeAsync()
{
    TaskMonitor.Create(InitializeMonkeyAsync);
}
```

The default error handler writes task failures to `Trace`. A monitor's `TaskCompleted` completes successfully after the wrapped task succeeds, faults, or is canceled. Await the original `Task` property when the caller must observe the task's exception or cancellation.

## Hot and cold monitors

`TaskMonitor.Create(...)` is hot by default: monitoring starts immediately.

Builders are cold by default:

```csharp
var monitor = new TaskMonitor.Builder(LoadAsync)
    .WithWhenCompleted(_ => IsLoading = false)
    .WithWhenFaulted(_ => ShowError())
    .Build();

monitor.Start();
```

`Start()` is idempotent. Subsequent calls do not invoke the task source again.

For a cold monitor, `Task` and `TaskCompleted` are `null` until `Start()` is called. A monitor created from an existing `Task` with `isHot: false` is also started by `Start()`.

Use `WithIsHot()` to make a builder start immediately:

```csharp
TaskMonitor.Create(LoadAsync, isHot: true);

var monitor = new TaskMonitor.Builder(LoadAsync)
    .WithIsHot()
    .Build();
```

## Callbacks

Callbacks are invoked in this order:

1. `whenCompleted`
2. Exactly one of `whenCanceled`, `whenFaulted`, or `whenSuccessfullyCompleted`

```csharp
TaskMonitor.Create(
    () => SaveAsync(cancellationToken),
    whenCompleted: _ => IsSaving = false,
    whenFaulted: monitor => ShowError(monitor.InnerException),
    whenSuccessfullyCompleted: _ => ShowSaved());
```

Callback failures are sent to the configured error handler and do not replace the wrapped task's result. Use `CancelCallbacks()` to keep monitoring the task without invoking callbacks.

## Tasks with a result

```csharp
var monitor = TaskMonitor<List<Monkey>>.Create(
    LoadMonkeysAsync,
    whenSuccessfullyCompleted: (_, monkeys) => Items = monkeys,
    defaultResult: new List<Monkey>());

await monitor.TaskCompleted;
List<Monkey> result = monitor.Result;
```

Before successful completion, `Result` returns `defaultResult`. If the source throws synchronously, `TaskWithResult` remains a faulted `Task<TResult>` instead of producing an `InvalidCastException`.

The parameter order differs between generic and non-generic `Create` overloads. Prefer named arguments for `name`, `isHot`, and `inNewTask`.

## Error handling

Configure the process-wide handler:

```csharp
TaskMonitorConfiguration.ErrorHandler = (monitor, message, exception) =>
{
    logger.LogError(exception, "{Monitor}: {Message}", monitor, message);
};
```

Or override it for one builder:

```csharp
var monitor = new TaskMonitor.Builder(LoadAsync)
    .WithErrorHandler((current, message, exception) =>
        telemetry.TrackException(exception))
    .Build();
```

Exceptions thrown by an error or statistics handler are traced but cannot fault `TaskCompleted` or prevent the remaining completion path.

## Cancellation

`TaskCanceledException` and other `OperationCanceledException` instances are treated as cancellation. A synchronous cancellation from a task source and a cancellation raised asynchronously both produce a canceled monitor and invoke `whenCanceled`.

Cancellation can optionally be treated as a fault:

```csharp
TaskMonitorConfiguration.ConsiderCanceledAsFaulted = true;
```

A builder-level value takes precedence:

```csharp
var monitor = new TaskMonitor.Builder(LoadAsync)
    .WithConsiderCanceledAsFaulted(false)
    .Build();
```

With this configuration, cancellation calls `whenCanceled` even if the global setting is `true`.

## Run on a thread-pool task

`inNewTask` or `InNewTask()` runs the complete task source through `Task.Run`, including synchronous code before its first `await`:

```csharp
var monitor = TaskMonitor.Create(
    () =>
    {
        PrepareLocally(); // Runs on the thread pool.
        return LoadAsync();
    },
    inNewTask: true);
```

Do not use this option for synchronous code that requires the UI thread or a particular `SynchronizationContext`.

## Statistics

```csharp
TaskMonitorConfiguration.LogStatistics = true;
TaskMonitorConfiguration.StatisticsHandler = (monitor, elapsed) =>
    telemetry.TrackMetric("task.duration", elapsed.TotalMilliseconds);
```

The built-in statistics handler writes a line such as:

```text
TaskMonitor|STATS|013|LoadMonkeys => Status: IsSuccessfullyCompleted, Executed in 42.5 ms
```

These settings are process-wide. Tests should reset them before and after each test.

## Builder API

| Method | Purpose |
| --- | --- |
| `WithWhenCompleted` | Runs after any completion |
| `WithWhenCanceled` | Runs after cancellation |
| `WithWhenFaulted` | Runs after a fault |
| `WithWhenSuccessfullyCompleted` | Runs after success and receives `TResult` for generic monitors |
| `WithConsiderCanceledAsFaulted` | Overrides global cancellation-as-fault behavior |
| `WithName` | Assigns a diagnostic name |
| `WithErrorHandler` | Assigns a monitor-specific error handler |
| `WithDefaultResult` | Sets the generic monitor's pre-completion result |
| `InNewTask` | Runs the complete source through `Task.Run` |
| `WithIsHot` | Starts during `Build()` |
| `Build` | Creates the monitor |

## Common scenarios

TaskMonitor is suitable for event and message handlers that must launch asynchronous work:

```csharp
private void OnMonkeyChanged(MonkeyChangedEventArgs args)
{
    TaskMonitor.Create(() => LoadMonkeyAsync(args.Monkey));
}
```

It can also replace a `ContinueWith` chain used for error reporting:

```csharp
TaskMonitor.Create(
    Task.Run(InitializeMonkey),
    whenFaulted: monitor => HandleException(monitor.InnerException));
```

For UI loading state, binding, and busy indicators, use [Sharpnado.TaskLoaderView](https://github.com/roubachof/Sharpnado.TaskLoaderView) or its `ViewModelLoader`/`NotifyTask` patterns where appropriate.

## Migration from 1.x to 2.0

### Platform

Version 2.0 targets `.NET 10` and `.NET 11`; the `net9.0` target has been removed. No public type or method signature changes are intended.

### Observable behavior changes

- `Start()` monitors a cold monitor created from an existing `Task`.
- `Start()` is idempotent.
- A cold generic monitor returns its configured default `Result` before startup.
- A monitor-level `WithConsiderCanceledAsFaulted(false)` overrides a global `true`.
- Exceptions from error/statistics handlers cannot escape the monitor's completion path.
- A generic source that throws synchronously produces a faulted `Task<T>`.
- `OperationCanceledException` is consistently treated as cancellation, including synchronous throws.
- `InNewTask()` runs the complete source, including its synchronous prefix, on the thread pool.
- `NotStartedTask.TaskCompleted` returns a completed task.

Review the cancellation, repeated-`Start`, and thread-affinity changes when upgrading consumers. The normal public API remains source and binary compatible.

## Origins

TaskMonitor was inspired by Stephen Cleary's [`NotifyTask`](https://blog.stephencleary.com/2013/01/announcing-async-mvvm.html). `NotifyTask` is designed for UI data binding and `INotifyPropertyChanged`; TaskMonitor is intended for general server, business, and UI fire-and-forget scenarios.

## License

MIT
