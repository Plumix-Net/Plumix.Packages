// Dart parity source (reference): pub.dev/packages/provider 6.1.5 (src/reassemble_handler.dart)

namespace Plumix.Provider;

/// <summary>
/// Implemented by a provided object that wants to know about hot reloads. Dart's <c>ReassembleHandler</c>.
/// </summary>
public interface IReassembleHandler
{
    /// <summary>Called when the application is reassembled, which happens during a hot reload.</summary>
    void Reassemble();
}
