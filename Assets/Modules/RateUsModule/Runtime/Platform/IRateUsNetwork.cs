namespace Game.RateUs
{
    /// <summary>Whether the device is online: only then does the window come up and Rate count.</summary>
    internal interface IRateUsNetwork
    {
        bool IsOnline { get; }
    }
}
