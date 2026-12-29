using UnityEngine;

namespace Game.AdaptivePerformance
{
    /// <summary>
    /// Fake, short loading-screen lines shown while <see cref="AdaptivePerformanceService"/> is calibrating. Pure
    /// flavor text, unrelated to what the service is actually doing.
    /// </summary>
    internal static class AdaptivePerformanceFunLogs
    {
        private readonly struct Entry
        {
            public readonly string Template;
            public readonly int MinValue;
            public readonly int MaxValue;

            public Entry(string template, int minValue = 0, int maxValue = 0)
            {
                Template = template;
                MinValue = minValue;
                MaxValue = maxValue;
            }

            public bool HasNumber => MaxValue > MinValue;
        }

        private static readonly Entry[] Entries =
        {
            new Entry("Calibrating GPU..."),
            new Entry("Counting {0} frames...", 100, 9999),
            new Entry("Bribing the GPU..."),
            new Entry("Warming up shaders..."),
            new Entry("Measuring frame time..."),
            new Entry("Tuning quality levels..."),
            new Entry("Feeding hungry pixels..."),
            new Entry("Detecting {0} bottlenecks...", 1, 12),
            new Entry("Cooling down GPU..."),
        };

        public static int Count => Entries.Length;

        public static string Format(int index)
        {
            Entry entry = Entries[index];
            return entry.HasNumber
                ? string.Format(entry.Template, Random.Range(entry.MinValue, entry.MaxValue + 1))
                : entry.Template;
        }
    }
}
