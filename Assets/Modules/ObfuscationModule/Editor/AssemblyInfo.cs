using System.Runtime.CompilerServices;

// Everything but the rename policy Obfuz instantiates by name stays internal; the tests reach the parsers, the rules
// writer and the preflight checks directly, and the AutoBuilder bridge runs the preflight.
[assembly: InternalsVisibleTo("Game.Obfuscation.Editor.Tests")]
[assembly: InternalsVisibleTo("Game.Obfuscation.AutoBuilder.Editor")]
