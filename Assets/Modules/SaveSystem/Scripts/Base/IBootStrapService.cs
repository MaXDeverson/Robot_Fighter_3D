namespace Game.SaveSystem
{
    /// <summary>
    /// A service that reads its saves at boot, not when it is built. The game calls <see cref="BootInitialize"/> once for
    /// every such service, in order, when the saves can be read: the services are built with the project context, and a
    /// storage may be ready only after that (a platform SDK that starts asynchronously).
    /// </summary>
    /// <remarks>
    /// Until then the service works on its defaults and must not write: a save written before the real one is read would
    /// replace it. Whoever reads the service's data on its own start does it after <see cref="BootInitialize"/>, or
    /// follows the service's change event.
    /// </remarks>
    public interface IBootStrapService
    {
        /// <summary>Reads the saves and starts the service with them. Called once.</summary>
        void BootInitialize();
    }
}
