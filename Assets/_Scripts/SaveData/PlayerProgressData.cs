using System.Collections.Generic;
using Game.SaveSystem;

/// <summary>What the player has earned and bought. Read and changed through <see cref="PlayerProgress"/>.</summary>
/// <remarks>The field names are the save format: renaming one loses its value in every player's save.</remarks>
public class PlayerProgressData : ISavableData
{
    /// <summary>The index of the furthest open mission, 0 for the first.</summary>
    public int FurthestOpenLevel;

    public int Cash;

    /// <summary>The number of the fighter taken into the mission.</summary>
    public int SelectedCharacter;

    /// <summary>The numbers of the fighters bought. Fighter 0 is free and never listed.</summary>
    public List<int> OwnedCharacters = new List<int>();

    public bool IsAdsRemoved;
}
