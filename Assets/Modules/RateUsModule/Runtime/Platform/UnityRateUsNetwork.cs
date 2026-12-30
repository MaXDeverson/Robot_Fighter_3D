using UnityEngine;

namespace Game.RateUs
{
    /// <summary>
    /// Online by <see cref="Application.internetReachability"/>: Wi-Fi or mobile data is on. It does not prove that the
    /// internet answers (a dead hotspot, a captive portal), which is enough here.
    /// </summary>
    internal sealed class UnityRateUsNetwork : IRateUsNetwork
    {
        public bool IsOnline => Application.internetReachability != NetworkReachability.NotReachable;
    }
}
