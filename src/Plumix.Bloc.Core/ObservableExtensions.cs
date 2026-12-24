// C#-only: subscribing with callbacks, as Dart's Stream.listen; IObservable<T> only takes an observer object.

namespace Plumix.Bloc;

/// <summary>Subscribes to a stream with callbacks. Dart's <c>Stream.listen</c>.</summary>
public static class ObservableExtensions
{
    /// <summary>Subscribes with callbacks.</summary>
    /// <typeparam name="T">The type of the values.</typeparam>
    /// <param name="source">The stream.</param>
    /// <param name="onNext">Called with every value.</param>
    /// <param name="onError">Called with an error that ends the stream; errors are ignored without it.</param>
    /// <param name="onCompleted">Called when the stream ends.</param>
    /// <returns>The subscription; dispose of it to stop listening.</returns>
    public static IDisposable Subscribe<T>(
        this IObservable<T> source,
        Action<T> onNext,
        Action<Exception>? onError = null,
        Action? onCompleted = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(onNext);
        return source.Subscribe(new CallbackObserver<T>(onNext, onError, onCompleted));
    }
}
