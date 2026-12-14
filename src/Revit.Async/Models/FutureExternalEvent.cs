using Autodesk.Revit.UI;
using Revit.Async.Exceptions;
using Revit.Async.ExternalEvents;
using Revit.Async.Interfaces;

namespace Revit.Async.Entities;

internal sealed class FutureExternalEvent : ICloneable, IDisposable
{
    private static readonly object InitializationLock = new();
    private static readonly SemaphoreSlim CreationLock = new(1, 1);
    private static FutureExternalEvent? _externalEventCreator;

    private readonly SemaphoreSlim? _executionLock;
    private ExternalEvent? _externalEvent;
    private Task<ExternalEvent>? _externalEventTask;
    private bool _disposed;

    private FutureExternalEvent(IExternalEventHandler handler, ExternalEvent externalEvent)
    {
        Handler = handler;
        _externalEvent = externalEvent;
        _externalEventTask = Task.FromResult(externalEvent);
        _executionLock = new SemaphoreSlim(1, 1);
    }

    private FutureExternalEvent(IExternalEventHandler handler, bool serializeExecution)
    {
        Handler = handler ?? throw new ArgumentNullException(nameof(handler));
        _executionLock = serializeExecution ? new SemaphoreSlim(1, 1) : null;
    }

    public FutureExternalEvent(IExternalEventHandler handler)
        : this(handler, serializeExecution: true)
    {
    }

    public IExternalEventHandler Handler { get; }

    internal static bool IsInitialized
    {
        get
        {
            lock (InitializationLock)
            {
                return _externalEventCreator is not null;
            }
        }
    }

    internal static FutureExternalEvent CreateTransient(IExternalEventHandler handler)
    {
        return new FutureExternalEvent(handler, serializeExecution: false);
    }

    public object Clone()
    {
        ThrowIfDisposed();
        var handler = Handler is ICloneable cloneable
            ? cloneable.Clone() as IExternalEventHandler
            : Handler;

        return new FutureExternalEvent(handler ??
            throw new InvalidOperationException($"Handler '{Handler.GetType().FullName}' returned an invalid clone."),
            serializeExecution: false);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _externalEvent?.Dispose();
        _executionLock?.Dispose();
    }

    internal static void Initialize(UIControlledApplication application)
    {
        Guard.ThrowIfNull(application, nameof(application));
        InitializeCore(() =>
        {
            var handler = new ExternalEventHandlerCreator();
            return new FutureExternalEvent(handler, ExternalEvent.Create(handler));
        });
    }

    internal static void Initialize(UIApplication application)
    {
        Guard.ThrowIfNull(application, nameof(application));
        InitializeCore(() =>
        {
            var handler = new ExternalEventHandlerCreator();
            return new FutureExternalEvent(handler, ExternalEvent.Create(handler));
        });
    }

    internal static void Shutdown()
    {
        lock (InitializationLock)
        {
            _externalEventCreator?.Dispose();
            _externalEventCreator = null;
        }
    }

    internal async Task<TResult> RunAsync<TParameter, TResult>(TParameter parameter)
    {
        ThrowIfDisposed();
        var executionLock = _executionLock;
        if (executionLock is not null)
        {
            await executionLock.WaitAsync().ConfigureAwait(false);
        }

        try
        {
            ThrowIfDisposed();
            var handler = (IGenericExternalEventHandler<TParameter, TResult>)Handler;
            var result = handler.Prepare(parameter);
            var externalEvent = await GetExternalEventAsync().ConfigureAwait(false);

            if (externalEvent.Raise() != ExternalEventRequest.Accepted)
            {
                throw new ExternalEventRejectedException();
            }

            return await result.ConfigureAwait(false);
        }
        finally
        {
            executionLock?.Release();
        }
    }

    private static void InitializeCore(Func<FutureExternalEvent> factory)
    {
        lock (InitializationLock)
        {
            _externalEventCreator ??= factory();
        }
    }

    private async Task<ExternalEvent> CreateAndCacheExternalEventAsync()
    {
        await CreationLock.WaitAsync().ConfigureAwait(false);
        var succeeded = false;
        try
        {
            FutureExternalEvent creator;
            lock (InitializationLock)
            {
                creator = _externalEventCreator ?? throw new RevitTaskNotInitializedException();
            }

            var created = await creator.RunAsync<IExternalEventHandler, ExternalEvent>(Handler).ConfigureAwait(false);
            _externalEvent = created;
            succeeded = true;
            return created;
        }
        finally
        {
            if (!succeeded)
            {
                _externalEventTask = null;
            }

            CreationLock.Release();
        }
    }

    private Task<ExternalEvent> GetExternalEventAsync()
    {
        return _externalEventTask ??= CreateAndCacheExternalEventAsync();
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(FutureExternalEvent));
        }
    }
}
