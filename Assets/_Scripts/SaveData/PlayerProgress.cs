using System;
using System.Collections.Generic;
using Game.SaveSystem;
using UnityEngine;
using Zenject;

/// <summary>
/// The player's progress: the missions open, the cash, the fighters and the purchases. The only place that reads and writes
/// <see cref="PlayerProgressData"/>.
/// </summary>
/// <remarks>
/// <para>
/// Bound in <c>BootInstaller</c> on the <c>ProjectContext</c>, loaded at boot. A player who updates from a version that
/// kept the progress in PlayerPrefs gets it from <see cref="LegacySaves"/> on the first launch.
/// </para>
/// <para>
/// A mission opened, a fighter or a purchase is saved at once. Cash is picked up in the middle of a fight, coin after
/// coin, so it is saved <see cref="CashSaveDelay"/> seconds after the first one and whenever the game is left.
/// </para>
/// </remarks>
public sealed class PlayerProgress : IBootStrapService, ITickable, IDisposable
{
    /// <summary>The index of the last of the 20 missions.</summary>
    public const int LastLevel = 19;

    /// <summary>The highest number of a fighter; 0 is the free one.</summary>
    public const int LastCharacter = 5;

    internal const float CashSaveDelay = 1f;
    private const float RetryDelay = 10f;

    private readonly SaveManager _saves;
    private readonly LegacySaves _legacy;

    private PlayerProgressData _data = new PlayerProgressData();
    private bool _isLoaded;
    private bool _isDirty;
    private float _saveAt;

    public PlayerProgress(SaveManager saves, LegacySaves legacy)
    {
        _saves = saves;
        _legacy = legacy;
    }

    /// <summary>The index of the furthest open mission, 0 for the first.</summary>
    public int FurthestOpenLevel => _data.FurthestOpenLevel;

    public bool AreAllLevelsOpen => _data.FurthestOpenLevel >= LastLevel;

    public int Cash => _data.Cash;

    public int SelectedCharacter => _data.SelectedCharacter;

    public bool IsAdsRemoved => _data.IsAdsRemoved;

    public bool OwnsAllCharacters
    {
        get
        {
            for (int i = 0; i <= LastCharacter; i++)
            {
                if (!OwnsCharacter(i))
                    return false;
            }

            return true;
        }
    }

    public void BootInitialize()
    {
        PlayerProgressData data = _saves.Load<PlayerProgressData>();
        bool isOld = false;
        if (data == null)
        {
            data = _legacy.ReadProgress();
            isOld = data != null;
        }

        _data = Checked(data ?? new PlayerProgressData());
        _isLoaded = true;
        if (isOld)
        {
            Debug.Log("[Saves] The progress of the version before is moved into the save file.");
            Save();
        }

        Application.focusChanged += OnFocusChanged;
        Application.quitting += SavePending;
    }

    public void Tick()
    {
        if (_isDirty && Time.realtimeSinceStartup >= _saveAt)
            Save();
    }

    public void Dispose()
    {
        Application.focusChanged -= OnFocusChanged;
        Application.quitting -= SavePending;
        SavePending();
    }

    public bool OwnsCharacter(int character)
    {
        return character == 0 || _data.OwnedCharacters.Contains(character);
    }

    /// <summary>Opens the mission after <paramref name="level"/> if it was the furthest one open.</summary>
    public void CompleteLevel(int level)
    {
        if (level != _data.FurthestOpenLevel || AreAllLevelsOpen)
            return;

        _data.FurthestOpenLevel++;
        Save();
    }

    public void OpenAllLevels()
    {
        if (AreAllLevelsOpen)
            return;

        _data.FurthestOpenLevel = LastLevel;
        Save();
    }

    public void AddCash(int amount)
    {
        if (amount == 0)
            return;

        _data.Cash += amount;
        if (!_isDirty)
            _saveAt = Time.realtimeSinceStartup + CashSaveDelay;
        _isDirty = true;
    }

    /// <summary>Takes the price and gives the fighter, both in one save. False when there is not enough cash.</summary>
    public bool TryBuyCharacter(int character, int price)
    {
        if (OwnsCharacter(character))
            return true;
        if (_data.Cash < price)
            return false;

        _data.Cash -= price;
        _data.OwnedCharacters.Add(character);
        Save();
        return true;
    }

    public void GiveAllCharacters()
    {
        if (OwnsAllCharacters)
            return;

        for (int i = 1; i <= LastCharacter; i++)
        {
            if (!OwnsCharacter(i))
                _data.OwnedCharacters.Add(i);
        }

        Save();
    }

    public void SelectCharacter(int character)
    {
        if (_data.SelectedCharacter == character)
            return;

        _data.SelectedCharacter = character;
        Save();
    }

    public void RemoveAds()
    {
        if (_data.IsAdsRemoved)
            return;

        _data.IsAdsRemoved = true;
        Save();
    }

    private void OnFocusChanged(bool hasFocus)
    {
        // The player switched to another app; the phone may close the game from here on without a word.
        if (!hasFocus)
            SavePending();
    }

    private void SavePending()
    {
        if (_isDirty)
            Save();
    }

    private void Save()
    {
        // Before the load the data is the defaults: writing them would replace the player's progress.
        if (!_isLoaded)
        {
            Debug.LogError("[Saves] The progress is changed before the boot has loaded it; the change is not saved.");
            return;
        }

        // Not written: Tick tries again.
        _isDirty = !_saves.TrySave(_data);
        if (_isDirty)
            _saveAt = Time.realtimeSinceStartup + RetryDelay;
    }

    private static PlayerProgressData Checked(PlayerProgressData data)
    {
        data.FurthestOpenLevel = Mathf.Clamp(data.FurthestOpenLevel, 0, LastLevel);
        data.SelectedCharacter = Mathf.Clamp(data.SelectedCharacter, 0, LastCharacter);
        if (data.OwnedCharacters == null)
            data.OwnedCharacters = new List<int>();
        return data;
    }
}
