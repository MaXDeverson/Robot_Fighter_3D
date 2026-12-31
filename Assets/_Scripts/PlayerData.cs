using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

public class PlayerData
{
    public int AllCash { get => _progress.Cash; private set => _progress.AddCash(value - _progress.Cash); }
    public int CurrentCash { get => _currentLevelCash; }
    private Action<int, int> _currentCashUpdate;
    private static PlayerData _currentPlayerData;
    private static PlayerProgress _progress;

    // Enter Play Mode Options keep static state between play sessions: the cash of the last level would outlive the saves
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        _currentPlayerData = null;
        _progress = null;
    }

    /// <summary>The saved progress all the cash goes to. Called at boot, before any scene object wakes.</summary>
    public static void UseProgress(PlayerProgress progress) => _progress = progress;

    private int _currentLevelCash;
    private PlayerData()
    {

    }

    public static PlayerData GetPlayerData()
    {
        if (_currentPlayerData == null)
        {
            _currentPlayerData = new PlayerData();
        }
        return _currentPlayerData;
    }
    public void DoubleCash()
    {
        AllCash += _currentLevelCash;
        _currentLevelCash *= 2;
        _currentCashUpdate?.Invoke(AllCash, _currentLevelCash);
    }

    public void AddCash(int cashCount)
    {
        AllCash += cashCount;
        _currentLevelCash += cashCount;
        _currentCashUpdate?.Invoke(AllCash, _currentLevelCash);
        Debug.Log("Add Cash");
    }
    public void SetActionCashUpdate(Action<int,int> action)
    {
        Debug.Log("Set Action");
        _currentCashUpdate -= action; // subscribed twice, it would outlive the single removal
        _currentCashUpdate += action;
    }
    public void RemoveActionCashUpdate(Action<int,int> action)
    {
        Debug.Log("Remove acton");
        _currentCashUpdate -= action;
    }

    public void RessetLevelCash() => _currentLevelCash = 0;
}
