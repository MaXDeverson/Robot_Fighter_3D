using System;

namespace Game.Ads
{
    /// <summary>
    /// Whether the stub ad network is to stand in for the real one right now.
    /// </summary>
    /// <remarks>
    /// Implemented outside the module and bound in the <c>ProjectContext</c> by an installer
    /// before the <c>AdsManagerInstaller</c>. It only matters when the installer's <b>Provider</b> is <c>Network</c>.
    /// Without a binding, as in this game, the network is used all the time.
    /// </remarks>
    public interface IAdsStubSource
    {
        /// <summary>Whether ads come from the stub instead of the real network now.</summary>
        bool UseStub { get; }

        /// <summary>Raised on the main thread whenever <see cref="UseStub"/> may have changed.</summary>
        event Action Changed;
    }
}
