namespace Game.RateUs
{
    /// <summary>
    /// What the module remembers between launches: whether the player has pressed Rate while online.
    /// </summary>
    public interface IRateUsStorage
    {
        bool HasRated { get; }

        void SetRated();
    }
}
