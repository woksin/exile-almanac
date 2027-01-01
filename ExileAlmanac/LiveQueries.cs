using System.Reactive;

namespace ExileAlmanac;

/// <summary>
/// Turns a derived observable into the subject shape Arc exposes as an observable query.
/// </summary>
public static class LiveQueries
{
    /// <summary>
    /// Wraps a read-only observable. Subscribing subscribes the source; unsubscribing releases it.
    /// </summary>
    /// <typeparam name="T">Type of the emitted view.</typeparam>
    /// <param name="source">The derived observable, typically a mapped <c>IReadModels.Observe</c>.</param>
    /// <returns>A subject that ignores writes and forwards the source.</returns>
    public static ISubject<T> AsLiveQuery<T>(this IObservable<T> source) =>
        System.Reactive.Subjects.Subject.Create<T>(Observer.Create<T>(_ => { }), source);

    /// <summary>
    /// An answer that stays the same while the almanac runs. It never completes, because a query that completes while its
    /// answer is being sent resets the stream every other query shares (Cratis/Arc#4443).
    /// </summary>
    /// <typeparam name="T">Type of the answer.</typeparam>
    /// <param name="answer">The answer.</param>
    /// <returns>An observable with that one value.</returns>
    public static IObservable<T> Always<T>(T answer) => Observable.Return(answer).Concat(Observable.Never<T>());
}
