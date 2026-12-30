using UnityEngine;

namespace Game.RateUs
{
    /// <summary>
    /// Keeps the answer in <see cref="PlayerPrefs"/>: one flag, and the module depends on no save system.
    /// </summary>
    internal sealed class PlayerPrefsRateUsStorage : IRateUsStorage
    {
        internal const string RatedKey = "RateUs.Rated";

        public bool HasRated => PlayerPrefs.GetInt(RatedKey, 0) == 1;

        public void SetRated()
        {
            PlayerPrefs.SetInt(RatedKey, 1);
            // Saved at once: the store's sheet may be the last thing the player sees before closing the game.
            PlayerPrefs.Save();
        }
    }
}
