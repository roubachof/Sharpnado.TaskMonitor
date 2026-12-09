# Sharpnado.TaskMonitor 2.0.0

## Platforms

- Targets .NET 10 (LTS) and .NET 11.
- Removes the `net9.0` target. Consumers still on .NET 9 should remain on 1.1.0.

## New

- `TaskMonitor.Builder.WithErrorHandler(...)` for monitor-specific error handling.
- Generic builder parity through `TaskMonitor<T>.Builder.WithErrorHandler(...)`.
- XML documentation is included in the NuGet package.

## Fixes

- `Start()` now monitors cold monitors created from an existing `Task`.
- `Start()` is idempotent and does not invoke a task source more than once.
- `TaskMonitor<T>.Result` returns the configured default result before a cold monitor starts.
- A monitor-level `WithConsiderCanceledAsFaulted(false)` overrides a global `true`.
- Exceptions raised by error or statistics handlers cannot fault `TaskCompleted` or skip the completion path.
- A generic source that throws synchronously produces a faulted `Task<T>` and no longer causes an `InvalidCastException` from `TaskWithResult`.
- `OperationCanceledException` is consistently reported as cancellation. Synchronous cancellation now produces a canceled monitor.
- `InNewTask()` / `inNewTask: true` runs the complete source, including its synchronous prefix, on the thread pool.
- `NotStartedTask.TaskCompleted` returns a completed task instead of `null`.

## Maintenance

- Test dependencies no longer restore the vulnerable transitive Newtonsoft.Json 9.0.1 dependency.
- StyleCop and the test toolchain are updated.
- README and XML documentation are rewritten.
- CI builds and tests on Linux, Windows, and macOS for .NET 10 and .NET 11.

## Breaking and observable behavior changes

- `net9.0` is no longer shipped.
- An explicit local `ConsiderCanceledAsFaulted` value now overrides the global setting.
- `inNewTask: true` moves synchronous source setup off the caller thread.
- Synchronous `OperationCanceledException` now invokes cancellation callbacks rather than fault callbacks.
- Repeated `Start()` calls no longer repeat the operation.
- `NotStartedTask.TaskCompleted` is no longer `null`.

No public type, member, or method signature changes are introduced.
