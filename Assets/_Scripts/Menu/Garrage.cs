using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Zenject;

public class Garrage : MonoBehaviour {
    [Inject] private PlayerProgress _progress;

	public GameObject MissionSelectionPanel;
    public GameObject MainMenuPanel, POS_ROT;
    
    private int count;
    public GameObject[] characters;
    public GameObject[] active_characters;
    public GameObject[] specs;
	public float speed = 2.5f;
	// By the number of the fighter; the first one is free.
	private static readonly int[] Prices = { 0, 7000, 13500, 16000, 20000 };
	public GameObject nextBtn,buyBtn, unlockallBtn;
	public GameObject lockPic;
	private int currCarPrice;
	public Text price, TotalEarning;
	public GameObject cashDialog;
	AsyncOperation ao;

    void OnEnable()
	{
        //GameObject.Find("Canvas").gameObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceCamera;
        EnableRespectivePanel.menuPanelNum = 2;
        count = 0;
        ActiveVehicles(count);
        // right away, not on the next Update: the gamepad selects Play when the panel opens
        UpdateBuyButtons();

        characters[count].transform.GetChild(0).transform.eulerAngles = POS_ROT.transform.eulerAngles;
        characters[count].transform.GetChild(0).transform.localPosition = POS_ROT.transform.position;

        if (_progress.OwnsAllCharacters)
            unlockallBtn.SetActive(false);

    }
	void Awake()
	{
		_progress.SelectCharacter(0);
	}
    
	// Esc, Android back and gamepad B press the Back button (GamepadButtonShortcut)
	void Update () {
		TotalEarning.text = PlayerData.GetPlayerData().AllCash + "$";
        UpdateBuyButtons();
	}

	void UpdateBuyButtons () {
        //for (int i = 0; i < characters.Length; i++)
        //{
        //    if (count == i)
        //    {
        //        specs[i].SetActive(true);
        //    }
        //    else
        //    {
        //        specs[i].SetActive(false);
        //    }
        //}

        if (count < 0)
        {
            count = characters.Length - 1;
        }
        if (count == characters.Length)
        {
            count = 0;
        }

        currCarPrice = Prices[count];
        bool isOwned = _progress.OwnsCharacter(count);
        if (isOwned) {
			price.text = "Owned".ToString ();
        } else {
			price.text = currCarPrice.ToString ();
        }
        //Debug.Log("count is" + count);
		if (isOwned) {
			buyBtn.SetActive (false);
            nextBtn.SetActive(true);
            lockPic.SetActive (false);
		} else {
			buyBtn.SetActive (true);
            nextBtn.SetActive(false);
            lockPic.SetActive (true);
		}
	}
   

    public void Next()
	{
		if (buyBtn.activeSelf == false) 
		{
            GameObject.Find("ClickSound").GetComponent<AudioSource>().Play();
            EnableRespectivePanel.menuPanelNum = 3;
            gameObject.SetActive (false);
			MissionSelectionPanel.SetActive (true);
			HideAllVehicles();
			_progress.SelectCharacter(count);
			GetComponent<Garrage> ().enabled = false;
			MissionSelectionPanel.GetComponent<MissionSelection> ().enabled = true;
		}
        //GameObject.Find("Canvas").gameObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

	}
	
	public void Buy()
	{
		GameObject.Find ("ClickSound").GetComponent<AudioSource> ().Play ();
        characters[count].transform.GetChild(0).transform.eulerAngles = POS_ROT.transform.eulerAngles;
        characters[count].transform.GetChild(0).transform.localPosition = POS_ROT.transform.position;

        if (!_progress.TryBuyCharacter(count, currCarPrice)) {
			HideAllVehicles ();
			cashDialog.SetActive (true);
		}
	}
	public void Back()
	{
		GameObject.Find ("ClickSound").GetComponent<AudioSource> ().Play ();
		gameObject.SetActive (false);
		MainMenuPanel.SetActive (true);
		MainMenuPanel.GetComponent<Main_Menu> ().enabled = true;
		GetComponent<Garrage> ().enabled = false;
		HideAllVehicles ();
        

        //GameObject.Find("Canvas").gameObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
    }
    public void LeftArrow()
	{
		GameObject.Find ("ClickSound").GetComponent<AudioSource> ().Play ();

        characters[count].transform.GetChild(0).transform.eulerAngles = POS_ROT.transform.eulerAngles;
        characters[count].transform.GetChild(0).transform.localPosition = POS_ROT.transform.position;

        do count = (count + characters.Length - 1) % characters.Length; while (characters[count] == null);
        ActiveVehicles(count);
    }
    public void RightArrow()
	{
        GameObject.Find ("ClickSound").GetComponent<AudioSource> ().Play ();

        characters[count].transform.GetChild(0).transform.eulerAngles = POS_ROT.transform.eulerAngles;
        characters[count].transform.GetChild(0).transform.localPosition = POS_ROT.transform.position;

        do count = (count + 1) % characters.Length; while (characters[count] == null);
        ActiveVehicles(count);
    }
	public void Ok()
	{
		GameObject.Find ("ClickSound").GetComponent<AudioSource> ().Play ();
		cashDialog.SetActive (false);
        ActiveVehicles(count);
	}

    public void AddMoney()
    {
        _progress.AddCash(10000);
    }

    
    public void ActiveVehicles(int j)
	{
        count = j;
		for (int i = 0; i < characters.Length; i++) {
			if (characters[i] == null) continue; // the number of a fighter who was removed
			if (i == j) {
                characters[i].SetActive (true);
                active_characters[i].SetActive(true);
                specs[i].SetActive(true);
               // Debug.Log(specs[i].name);
			} else {
                characters[i].SetActive (false);
                active_characters[i].SetActive(false);
                specs[i].SetActive(false);
			}
		}
	}

	void HideAllVehicles ()
	{
		for (int i = 0; i < characters.Length; i++) {
			if (characters[i] == null) continue; // the number of a fighter who was removed
            characters[i].SetActive (false);
		}
	}
}
