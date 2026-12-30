using System.Collections.Generic;

namespace Game.AutoBuilder
{
    /// <summary>
    /// A check another module adds to the AutoBuilder's own: its errors and warnings show under Checks in the window,
    /// and an error stops the build before it starts, like any other. The AutoBuilder finds every class implementing
    /// it, in any editor assembly, and creates it through its parameterless constructor — so the module that owns the
    /// check references the AutoBuilder, never the other way round.
    /// </summary>
    /// <remarks>
    /// The window runs the checks every couple of seconds while it is drawn, a build runs them once more right before
    /// it starts: keep them quick and free of side effects.
    /// </remarks>
    public interface IAutoBuilderCheck
    {
        /// <param name="development">The build to check is a Development build.</param>
        /// <param name="forStore">
        /// The build to check is a release AAB, the one uploaded to Google Play.
        /// </param>
        void Run(bool development, bool forStore, AutoBuilderCheckReport report);
    }

    /// <summary>What an <see cref="IAutoBuilderCheck"/> found.</summary>
    public sealed class AutoBuilderCheckReport
    {
        internal readonly List<PreflightIssue> Issues = new List<PreflightIssue>();

        /// <summary>Not built until it is fixed.</summary>
        public void Error(string message) => Issues.Add(new PreflightIssue(PreflightSeverity.Error, message));

        /// <summary>Shown; the build goes on.</summary>
        public void Warning(string message) => Issues.Add(new PreflightIssue(PreflightSeverity.Warning, message));
    }
}
