using Revit.Async.Extensions;
using Revit.Async.Interfaces;
using Xunit;

namespace Revit.Async.Tests;

public sealed class ExternalEventResultHandlerExtensionsTests
{
    [Fact]
    public async Task Wait_sets_result()
    {
        var handler = new TestResultHandler<int>();

        handler.Wait(() => 42);

        Assert.Equal(42, await handler.Result);
    }

    [Fact]
    public async Task Wait_propagates_exception()
    {
        var handler = new TestResultHandler<int>();
        var expected = new InvalidOperationException("Failure");

        handler.Wait<int>(() => throw expected);

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Result);
        Assert.Same(expected, actual);
    }

    [Fact]
    public async Task Await_sets_result()
    {
        var handler = new TestResultHandler<int>();

        await handler.Await(Task.FromResult(42));

        Assert.Equal(42, await handler.Result);
    }

    [Fact]
    public async Task Await_propagates_exception()
    {
        var handler = new TestResultHandler<int>();
        var expected = new InvalidOperationException("Failure");

        await handler.Await(Task.FromException<int>(expected));

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Result);
        Assert.Same(expected, actual);
    }

    [Fact]
    public async Task Await_propagates_cancellation()
    {
        var handler = new TestResultHandler<int>();

        await handler.Await(Task.FromCanceled<int>(new CancellationToken(true)));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => handler.Result);
    }

    [Fact]
    public async Task Await_sets_result_when_task_completes_later()
    {
        var handler = new TestResultHandler<int>();
        var source = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var awaiting = handler.Await(source.Task);
        source.SetResult(42);
        await awaiting;

        Assert.Equal(42, await handler.Result);
    }

    [Fact]
    public async Task Await_propagates_exception_when_task_completes_later()
    {
        var handler = new TestResultHandler<int>();
        var source = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var expected = new InvalidOperationException("Failure");

        var awaiting = handler.Await(source.Task);
        source.SetException(expected);
        await awaiting;

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Result);
        Assert.Same(expected, actual);
    }

    [Fact]
    public async Task Await_propagates_cancellation_when_task_completes_later()
    {
        var handler = new TestResultHandler<int>();
        var source = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var awaiting = handler.Await(source.Task);
#if NET8_0_OR_GREATER
        source.SetCanceled(TestContext.Current.CancellationToken);
#else
        source.SetCanceled();
#endif
        await awaiting;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => handler.Result);
    }

    [Fact]
    public async Task Await_ContinueWith_sets_result()
    {
        var handler = new TestResultHandler<int>();

        handler.Await(Task.FromResult(21), value => handler.SetResult(value * 2));

        Assert.Equal(42, await handler.Result);
    }

    [Fact]
    public async Task Await_ContinueWith_WithResultHandler_sets_result()
    {
        var handler = new TestResultHandler<int>();

        handler.Await(Task.FromResult(21), (value, resultHandler) => resultHandler.SetResult(value * 2));

        Assert.Equal(42, await handler.Result);
    }

    [Fact]
    public async Task Await_ContinueWith_propagates_exception()
    {
        var handler = new TestResultHandler<int>();
        var expected = new InvalidOperationException("Failure");

        handler.Await(Task.FromException<int>(expected), _ => { });

        var actual = await Assert.ThrowsAsync<AggregateException>(() => handler.Result);
        Assert.Same(expected, Assert.Single(actual.InnerExceptions));
    }

    [Fact]
    public async Task Await_ContinueWith_WithResultHandler_propagates_exception()
    {
        var handler = new TestResultHandler<int>();
        var expected = new InvalidOperationException("Failure");

        handler.Await(Task.FromException<int>(expected), (_, _) => { });

        var actual = await Assert.ThrowsAsync<AggregateException>(() => handler.Result);
        Assert.Same(expected, Assert.Single(actual.InnerExceptions));
    }

    [Fact]
    public async Task Await_ContinueWith_propagates_cancellation()
    {
        var handler = new TestResultHandler<int>();

        handler.Await(Task.FromCanceled<int>(new CancellationToken(true)), _ => { });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => handler.Result);
    }

    [Fact]
    public async Task Await_ContinueWith_WithResultHandler_propagates_cancellation()
    {
        var handler = new TestResultHandler<int>();

        handler.Await(Task.FromCanceled<int>(new CancellationToken(true)), (_, _) => { });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => handler.Result);
    }

    [Fact]
    public void Wait_throws_when_result_handler_is_null()
    {
        IExternalEventResultHandler<int>? handler = null;

        Assert.Throws<ArgumentNullException>(() => handler!.Wait(() => 42));
    }

    [Fact]
    public void Wait_throws_when_function_is_null()
    {
        var handler = new TestResultHandler<int>();

        Assert.Throws<ArgumentNullException>(() => handler.Wait(null!));
    }

    [Fact]
    public async Task Await_returns_faulted_task_when_result_handler_is_null()
    {
        IExternalEventResultHandler<int>? handler = null;

        var awaiting = handler!.Await(Task.FromResult(42));

        await Assert.ThrowsAsync<ArgumentNullException>(() => awaiting);
    }

    [Fact]
    public async Task Await_returns_faulted_task_when_task_is_null()
    {
        var handler = new TestResultHandler<int>();

        var awaiting = handler.Await<int>(null!);

        await Assert.ThrowsAsync<ArgumentNullException>(() => awaiting);
    }

    private sealed class TestResultHandler<TResult> : IExternalEventResultHandler<TResult>
    {
        private readonly TaskCompletionSource<TResult> _completionSource =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<TResult> Result => _completionSource.Task;

        public void Cancel()
        {
            _completionSource.TrySetCanceled();
        }

        public void SetResult(TResult result)
        {
            _completionSource.TrySetResult(result);
        }

        public void ThrowException(Exception exception)
        {
            _completionSource.TrySetException(exception);
        }
    }
}
