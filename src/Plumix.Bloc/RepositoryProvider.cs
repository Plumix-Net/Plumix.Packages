// Dart parity source (reference): pub.dev/packages/flutter_bloc 9.1.1 (src/repository_provider.dart,
// src/multi_repository_provider.dart)

using Plumix.Foundation;
using Plumix.Provider;
using Plumix.Widgets;

namespace Plumix.Bloc;

/// <summary>
/// Provides a repository to the widgets below: they get it with <c>context.Read&lt;T&gt;()</c> or <see cref="Of"/>.
/// For blocs use <see cref="BlocProvider{TBloc}"/>. Dart's <c>RepositoryProvider</c>.
/// </summary>
/// <typeparam name="T">The type the repository is looked up by: the exact type argument, not a base type.</typeparam>
public class RepositoryProvider<T> : Provider<T>
{
    /// <summary>Creates the repository.</summary>
    /// <param name="create">Creates the repository.</param>
    /// <param name="dispose">Called with the repository when the provider leaves the tree.</param>
    /// <param name="child">The widget below; optional only in a <see cref="MultiRepositoryProvider"/>.</param>
    /// <param name="lazy">Whether to wait with the creation until the repository is first read; true by
    /// default.</param>
    /// <param name="key">The key of the widget.</param>
    public RepositoryProvider(
        Func<BuildContext, T> create,
        Action<T>? dispose = null,
        Widget? child = null,
        bool? lazy = null,
        Key? key = null)
        : base(
            create: create,
            dispose: dispose is null ? null : (_, value) => dispose(value),
            lazy: lazy,
            child: child,
            key: key)
    {
    }

    /// <summary>Provides an existing repository. Dart's <c>RepositoryProvider.value</c>.</summary>
    /// <param name="value">The repository.</param>
    /// <param name="child">The widget below; optional only in a <see cref="MultiRepositoryProvider"/>.</param>
    /// <param name="key">The key of the widget.</param>
    public RepositoryProvider(T value, Widget? child = null, Key? key = null)
        : base(value: value, child: child, key: key)
    {
    }

    /// <summary>Gets the repository from the nearest provider above.</summary>
    /// <param name="context">The context to look up from.</param>
    /// <param name="listen">Whether to rebuild the widget of the context when the repository is replaced.</param>
    /// <exception cref="FlutterError">There is no such provider.</exception>
    public static new T Of(BuildContext context, bool listen = false)
    {
        try
        {
            return Provider.Provider.Of<T>(context, listen);
        }
        catch (ProviderNotFoundException error) when (error.ValueType == typeof(T))
        {
            string name = typeof(T).Name;
            throw new FlutterError(
                $"""
                RepositoryProvider.Of() called with a context that does not contain a repository of type {name}.
                No ancestor could be found starting from the context that was passed to RepositoryProvider<{name}>.Of().

                This can happen if the context you used comes from a widget above the RepositoryProvider.

                The context used was: {context}
                """);
        }
    }
}

/// <summary>
/// Nests several <see cref="RepositoryProvider{T}"/> without the indentation. Dart's
/// <c>MultiRepositoryProvider</c>.
/// </summary>
/// <param name="providers">The providers, the outermost first, without children of their own.</param>
/// <param name="child">The widget below all of them.</param>
/// <param name="key">The key of the widget.</param>
public class MultiRepositoryProvider(IReadOnlyList<ISingleChildWidget> providers, Widget child, Key? key = null)
    : MultiProvider(providers, child ?? throw new ArgumentNullException(nameof(child)), key: key);
