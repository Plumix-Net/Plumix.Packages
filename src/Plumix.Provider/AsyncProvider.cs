// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/async_provider.dart)

using Plumix.Foundation;
using Plumix.Widgets;

namespace Plumix.Provider;

/// <summary>
/// Listens to an <see cref="IObservable{T}"/> (Plumix's counterpart of Dart's <c>Stream</c>) and exposes its latest
/// value. Dart's <c>StreamProvider</c>.
/// </summary>
/// <typeparam name="T">The type of the values.</typeparam>
public class StreamProvider<T> : DeferredInheritedProvider<IObservable<T>?, T>
{
    /// <summary>Creates a stream, listens to it and exposes its latest value.</summary>
    /// <param name="create">Creates the stream, once, when the value is first read.</param>
    /// <param name="initialData">The value until the stream emits.</param>
    /// <param name="catchError">Turns an error of the stream into a value. Without it errors are reported to
    /// <see cref="FlutterError.OnError"/> and the last value stays.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="lazy">Pass <c>false</c> to listen at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public StreamProvider(
        Func<BuildContext, IObservable<T>?> create,
        T initialData,
        Func<BuildContext, Exception, T>? catchError = null,
        Func<T, T, bool>? updateShouldNotify = null,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create,
            startListening: AsyncListening.Stream(initialData, catchError),
            updateShouldNotify: updateShouldNotify,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }

    /// <summary>Listens to an existing stream and exposes its latest value.</summary>
    /// <param name="value">The stream.</param>
    /// <param name="initialData">The value until the stream emits.</param>
    /// <param name="catchError">Turns an error of the stream into a value. Without it errors are reported to
    /// <see cref="FlutterError.OnError"/> and the last value stays.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="lazy">Pass <c>false</c> to listen at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public StreamProvider(
        IObservable<T>? value,
        T initialData,
        Func<BuildContext, Exception, T>? catchError = null,
        Func<T, T, bool>? updateShouldNotify = null,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            value: value,
            startListening: AsyncListening.Stream(initialData, catchError),
            updateShouldNotify: updateShouldNotify,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

/// <summary>
/// Listens to a <see cref="Task{TResult}"/> (Dart's <c>Future</c>) and exposes its result once there is one.
/// Dart's <c>FutureProvider</c>.
/// </summary>
/// <typeparam name="T">The type of the result.</typeparam>
public class FutureProvider<T> : DeferredInheritedProvider<Task<T>?, T>
{
    /// <summary>Starts a task and exposes its result.</summary>
    /// <param name="create">Starts the task, once, when the value is first read.</param>
    /// <param name="initialData">The value until the task completes.</param>
    /// <param name="catchError">Turns a failure of the task into a value. Without it failures are reported to
    /// <see cref="FlutterError.OnError"/> and <paramref name="initialData"/> stays.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="lazy">Pass <c>false</c> to start at once instead of on the first read.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public FutureProvider(
        Func<BuildContext, Task<T>?> create,
        T initialData,
        Func<BuildContext, Exception, T>? catchError = null,
        Func<T, T, bool>? updateShouldNotify = null,
        bool? lazy = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            create: create,
            startListening: AsyncListening.Future(initialData, catchError),
            updateShouldNotify: updateShouldNotify,
            lazy: lazy,
            builder: builder,
            child: child,
            key: key)
    {
    }

    /// <summary>Exposes the result of an existing task. Never lazy, as in Dart.</summary>
    /// <param name="value">The task.</param>
    /// <param name="initialData">The value until the task completes.</param>
    /// <param name="catchError">Turns a failure of the task into a value. Without it failures are reported to
    /// <see cref="FlutterError.OnError"/> and <paramref name="initialData"/> stays.</param>
    /// <param name="updateShouldNotify">Whether a new value rebuilds the readers; by default, when it is not equal
    /// to the previous one.</param>
    /// <param name="builder">Builds the subtree with a context that can already read the value.</param>
    /// <param name="child">The subtree that gains access to the value.</param>
    /// <param name="key">The widget key.</param>
    public FutureProvider(
        Task<T>? value,
        T initialData,
        Func<BuildContext, Exception, T>? catchError = null,
        Func<T, T, bool>? updateShouldNotify = null,
        TransitionBuilder? builder = null,
        Widget? child = null,
        Key? key = null)
        : base(
            value: value,
            startListening: AsyncListening.Future(initialData, catchError),
            updateShouldNotify: updateShouldNotify,
            lazy: false,
            builder: builder,
            child: child,
            key: key)
    {
    }
}

internal static class AsyncListening
{
    public static DeferredStartListening<IObservable<T>?, T> Stream<T>(
        T initialData,
        Func<BuildContext, Exception, T>? catchError)
        => (context, setState, controller, _) =>
        {
            if (!context.HasValue)
            {
                setState(initialData);
            }

            if (controller is null)
            {
                return static () => { };
            }

            var observer = new StreamObserver<T>(
                setState,
                error => HandleError(context, setState, catchError, error, "StreamProvider", controller));
            IDisposable subscription = controller.Subscribe(observer);
            return () =>
            {
                observer.Cancel();
                subscription.Dispose();
            };
        };

    public static DeferredStartListening<Task<T>?, T> Future<T>(
        T initialData,
        Func<BuildContext, Exception, T>? catchError)
        => (context, setState, controller, _) =>
        {
            if (!context.HasValue)
            {
                setState(initialData);
            }

            bool canceled = false;

            // A Dart future never answers synchronously, not even a completed one, and always on the UI thread.
            controller?.ContinueWith(
                task => EventLoop.ScheduleMicrotask(() =>
                {
                    if (canceled)
                    {
                        return;
                    }

                    if (task.IsCompletedSuccessfully)
                    {
                        setState(task.Result);
                    }
                    else
                    {
                        Exception error = task.Exception?.InnerException ?? new TaskCanceledException(task);
                        HandleError(context, setState, catchError, error, "FutureProvider", controller);
                    }
                }),
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
            return () => canceled = true;
        };

    private static void HandleError<T>(
        BuildContext context,
        Action<T> setState,
        Func<BuildContext, Exception, T>? catchError,
        Exception error,
        string provider,
        object source)
    {
        if (catchError is not null)
        {
            setState(catchError(context, error));
            return;
        }

        FlutterError.ReportError(new FlutterErrorDetails(
            new FlutterError(
                $"An exception was thrown by {source.GetType().Name} listened by\n"
                + $"{provider}<{typeof(T).Name}>, but no `catchError` was provided.\n\nException:\n{error}"),
            stack: error.StackTrace,
            library: "provider"));
    }

    /// <summary>
    /// Hands events to the framework thread: a Dart stream has no other, an <see cref="IObservable{T}"/> may emit
    /// anywhere. On the framework thread events go straight through.
    /// </summary>
    private sealed class StreamObserver<T>(Action<T> onNext, Action<Exception> onError) : IObserver<T>
    {
        private volatile bool _canceled;

        public void Cancel() => _canceled = true;

        public void OnCompleted()
        {
        }

        public void OnError(Exception error) => Deliver(() => onError(error));

        public void OnNext(T value) => Deliver(() => onNext(value));

        private void Deliver(Action action)
        {
            if (_canceled)
            {
                return;
            }

            if (EventLoop.IsFrameworkThread)
            {
                action();
                return;
            }

            EventLoop.ScheduleMicrotask(() =>
            {
                if (!_canceled)
                {
                    action();
                }
            });
        }
    }
}
