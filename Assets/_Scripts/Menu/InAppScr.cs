using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class InAppScr : MonoBehaviour
{
    public GameObject removeAds, unlock_players, unlock_levels, unlock_everything;

    [Inject] private Purchaser _purchaser;
    [Inject] private PlayerProgress _progress;

    private void OnEnable()
    {
        _purchaser.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        _purchaser.Changed -= Refresh;
    }

    private void Refresh()
    {
        bool unlockCharacters = _progress.OwnsAllCharacters;
        unlock_players.GetComponent<Button>().interactable = !unlockCharacters;
        if (_progress.IsAdsRemoved)
        {
            removeAds.GetComponent<Button>().interactable = false;
        }
        if (_progress.AreAllLevelsOpen)
        {
            unlock_levels.GetComponent<Button>().interactable = false;
        }
        if (_progress.AreAllLevelsOpen && _progress.IsAdsRemoved && unlockCharacters)
        {
            unlock_everything.GetComponent<Button>().interactable = false;
        }
    }
    
}
