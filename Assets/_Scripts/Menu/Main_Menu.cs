using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Game.Privacy;
using Game.SaveSystem;
using Zenject;

public class Main_Menu : MonoBehaviour {

    [Inject] private IPrivacyService _privacy;
    [Inject] private SceneLoader _sceneLoader;
    [Inject] private Purchaser _purchaser;
    [Inject] private PlayerProgress _progress;
    [Inject] private SettingsManager _settings;
    [Inject] private SaveManager _saves;

    public GameObject removeAdBtn, unlockallBtn, SelectionPanel;
	public GameObject MissionSelectionPanel;
	public GameObject quitPanel;
	public GameObject settingsPanel, inappPanel;
	public Text TotalEarning;

    public Image soundB, musicB;
    public AudioSource music;
    public static int inappCounterVar = 0;

    // Use this for initialization
    void OnEnable () {
        //GameObject.Find("Canvas").gameObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        
        EnableRespectivePanel.menuPanelNum = 1;
        _purchaser.Changed += HideRemoveAdsWhenOwned;
        HideRemoveAdsWhenOwned();
        if (IsEverythingUnlocked())
        {
            unlockallBtn.SetActive(false);
        }

        if(inappCounterVar % 3 == 0)
        {
            print("Counter Panel : " + inappCounterVar);
            if (!IsEverythingUnlocked())
            {
                Invoke("InAppPanel", 0.5f);
            }
            
        }
        inappCounterVar++;
       
        //iconAd.SetActive(true);
    }

    void OnDisable()
    {
        _purchaser.Changed -= HideRemoveAdsWhenOwned;
    }

    bool IsEverythingUnlocked()
    {
        return _progress.AreAllLevelsOpen && _progress.IsAdsRemoved && _progress.OwnsAllCharacters;
    }

    void HideRemoveAdsWhenOwned()
    {
        if (_purchaser.IsAdsRemoved)
            removeAdBtn.SetActive(false);
    }

    void Start()
	{
        music = GameObject.Find("AudioSource").GetComponent<AudioSource>();

        soundB.fillAmount = _settings.SfxVolume;
        musicB.fillAmount = _settings.MusicVolume;
    }

    // Esc, Android back and gamepad B press the Back button of the open panel (GamepadButtonShortcut)
    void Update()
	{
        AudioListener.volume = soundB.fillAmount;
        music.volume = musicB.fillAmount;
        _settings.SetVolumes(musicB.fillAmount, soundB.fillAmount);

        TotalEarning.text = _progress.Cash + "$";
	}
	
	public void Play()
	{
        EnableRespectivePanel.menuPanelNum = 2;
        GameObject.Find ("ClickSound").GetComponent<AudioSource> ().Play ();
        gameObject.SetActive(false);
        GetComponent<Main_Menu>().enabled = false;
        SelectionPanel.SetActive(true);
        SelectionPanel.GetComponent<Garrage>().enabled = true;
    }
    
    public void More()
	{
		GameObject.Find ("ClickSound").GetComponent<AudioSource> ().Play ();
        Application.OpenURL("https://neonwhitepink.github.io/");
    }

    public void Privacy()
    {
        GameObject.Find("ClickSound").GetComponent<AudioSource>().Play();
        _privacy.OpenPrivacyPolicy();
    }

    public void RateUs()
    {
        GameObject.Find("ClickSound").GetComponent<AudioSource>().Play();
        Application.OpenURL("https://play.google.com/store/apps/details?id=com.developmax.SumoRobotsFighter3D");
    }

    public void Exit()
	{
		GameObject.Find ("ClickSound").GetComponent<AudioSource> ().Play ();
		quitPanel.SetActive (true);
	}
	public void Quit_Yes()
	{
        GameObject.Find ("ClickSound").GetComponent<AudioSource> ().Play ();
		Application.Quit();
	}
	public void Quit_No()
	{
        GameObject.Find("ClickSound").GetComponent<AudioSource>().Play();
        quitPanel.SetActive (false);
	}

	public void Settings()
	{
		GameObject.Find ("ClickSound").GetComponent<AudioSource> ().Play ();
		settingsPanel.SetActive (true);
	}
	public void BackFromSettings()
	{
		GameObject.Find ("ClickSound").GetComponent<AudioSource> ().Play ();
		settingsPanel.SetActive (false);
	}

    void InAppPanel()
    {
       // inappPanel.SetActive(true);
      
    }
    public void Shop()
    {
        GameObject.Find("ClickSound").GetComponent<AudioSource>().Play();
        inappPanel.SetActive(true);
    }
    public void BackFromInApp()
    {
        GameObject.Find("ClickSound").GetComponent<AudioSource>().Play();
        inappPanel.SetActive(false);

    }

    public void Add10K()
    {
        _progress.AddCash(10000);
    }
    // The admin button: the same as the purchase, without the store
    public void RemoveAds()
    {
        _purchaser.Unlock(Purchaser.RemoveAdsId);
        Debug.Log("Remove ads");
    }
    public void UnlockAllLevels()
    {
        _progress.OpenAllLevels();
        Debug.Log("Unlock all levels");
    }
    public void ResetGame()
    {
        // Not the scene alone: what the project context holds in memory (the quality level, the ads) would outlive the saves.
        _sceneLoader.RestartFromBoot(() => GameSaves.DeleteAll(_saves));
    }
    public void IncSound()
    {
        GameObject.Find("ClickSound").GetComponent<AudioSource>().Play();
        if (soundB.fillAmount < 1)
            soundB.fillAmount += 0.2f;
    }
    public void DecSound()
    {
        GameObject.Find("ClickSound").GetComponent<AudioSource>().Play();
        if (soundB.fillAmount > 0)
            soundB.fillAmount -= 0.2f;
    }

    public void IncMusic()
    {
        GameObject.Find("ClickSound").GetComponent<AudioSource>().Play();
        if (musicB.fillAmount < 1)
            musicB.fillAmount += 0.2f;
    }
    public void DecMusic()
    {
        GameObject.Find("ClickSound").GetComponent<AudioSource>().Play();
        if (musicB.fillAmount > 0)
            musicB.fillAmount -= 0.2f;
    }

}
