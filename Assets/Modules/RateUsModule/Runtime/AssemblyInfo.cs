using System.Runtime.CompilerServices;

// The tests drive the manager through fakes of the internal store, storage and window, and fill the config through an
// internal hook instead of SerializedObject.
[assembly: InternalsVisibleTo("Game.RateUs.Tests")]
