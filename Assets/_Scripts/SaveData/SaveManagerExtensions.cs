using System;
using Game.SaveSystem;
using UnityEngine;

public static class SaveManagerExtensions
{
    /// <summary>
    /// Saves, and on a failure (a full disk) logs it instead of throwing: the player's data is still in memory, and what
    /// they were doing, like finishing a mission, must go on.
    /// </summary>
    /// <returns>False when nothing was written.</returns>
    public static bool TrySave<T>(this SaveManager saves, T data) where T : ISavableData
    {
        try
        {
            saves.Save(data);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"[Saves] {typeof(T).Name} could not be saved: {exception.Message}");
            return false;
        }
    }
}
