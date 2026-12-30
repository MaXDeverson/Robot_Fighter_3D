namespace Game.SaveSystem
{
    /// <summary>
    /// Accepts plain saves under every key, always. For the editor, where a save is edited by hand on purpose: a JSON
    /// file put into the save folder is read and encrypted like an old save of a player. Never in a build.
    /// </summary>
    public sealed class OpenPlainSaveGate : IPlainSaveGate
    {
        public bool Accepts(string key) => true;

        public void Close(string key)
        {
        }
    }
}
