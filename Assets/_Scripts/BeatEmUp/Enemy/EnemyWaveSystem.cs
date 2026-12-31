using Game.Events;
using Game.Gameplay.Events;
using Game.RateUs;
using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using Zenject;

public class EnemyWaveSystem : MonoBehaviour
{
    [Inject] private IEventPublisher _events;
    [Inject] private IRateUsService _rateUs;
    [Inject] private PlayerProgress _progress;

    public int MaxAttackers = 3; //the maximum number of enemies that can attack the player simultaneously 

    [Header("List of enemy Waves")]
    public EnemyWave[] EnemyWaves;
    public int currentWave;

    [Header("Slow Motion Settings")]
    public bool activateSlowMotionOnLastHit;
    public float effectDuration = 1.5f;

    [Header("Load level On Finish")]
    public bool loadNewLevel;
    public string levelName;
    [Header("Dor Animation")]
    [SerializeField] private Openable _openable;
    [SerializeField] private CameraFollow _camera;
    [SerializeField] private BoxCollider _finishCollider;
    // [SerializeField] private List<float> _maxValues;
    private bool _levelCompleteStarted;
    void OnEnable()
    {
        EnemyActions.OnUnitDestroy += onUnitDestroy;
    }

    void OnDisable()
    {
        EnemyActions.OnUnitDestroy -= onUnitDestroy;
    }

    void Awake()
    {
        if (enabled) DisableAllEnemies();
        EnemyOutfits.Deal(EnemyWaves);
    }

    public void Init()
    {
        // _camera.MaxRight = _maxValues[0];
    }
    public void SetFinishOpenable(Openable op)
    {
        _openable = op;
    }
    void Start()
    {
        if (_openable != null)
        {
            _openable.OnEntered += obj =>
            {
                StartLevelComplete();
            };
            _openable.PhysicRestriction = _finishCollider.gameObject;
        }
        currentWave = 0;
       // if (_openable)
        UpdateAreaColliders();
        StartNewWave();

    }

    //Disable all the enemies
    void DisableAllEnemies()
    {
        foreach (EnemyWave wave in EnemyWaves)
        {
            for (int i = 0; i < wave.EnemyList.Count; i++)
            {
                if (wave.EnemyList[i] != null)
                {

                    //deactivate enemy
                    wave.EnemyList[i].SetActive(false);
                }
                else
                {

                    //remove empty fields from the list
                    wave.EnemyList.RemoveAt(i);
                }
            }
            foreach (GameObject g in wave.EnemyList)
            {
                if (g != null) g.SetActive(false);
            }
        }
    }

    //Start a new enemy wave
    public void StartNewWave()
    {

        //hide UI hand pointer
        HandPointer hp = GameObject.FindObjectOfType<HandPointer>();
        if (hp != null) hp.DeActivateHandPointer();

        //activate enemies
        foreach (GameObject g in EnemyWaves[currentWave].EnemyList)
        {
            if (g != null) g.SetActive(true);
        }
        Invoke("SetEnemyTactics", .1f);
    }

    //Update Area Colliders
    void UpdateAreaColliders()
    {

        //switch current area collider to a trigger
        if (currentWave > 0)
        {
            BoxCollider areaCollider = EnemyWaves[currentWave - 1].AreaCollider;
            if (areaCollider != null)
            {
                areaCollider.enabled = true;
                areaCollider.isTrigger = true;
                areaCollider.gameObject.layer = 0;
                AreaColliderTrigger act = areaCollider.gameObject.AddComponent<AreaColliderTrigger>();
                act.EnemyWaveSystem = this;
                for(int i = 0;i< areaCollider.transform.childCount;i++)
                {
                    areaCollider.transform.GetChild(i).gameObject.SetActive(false);
                }
            }
        }

        //set next collider as camera area restrictor
        CameraFollow cf = GameObject.FindObjectOfType<CameraFollow>();
        if (EnemyWaves[currentWave].AreaCollider != null)
        {
            EnemyWaves[currentWave].AreaCollider.gameObject.SetActive(true);

            cf.SetRestrictionCollider(EnemyWaves[currentWave].AreaCollider);
        }
        else
        {
            cf.SetRestrictionCollider(_openable.PhysicRestriction.GetComponent<BoxCollider>());
        }
        //show UI hand pointer
        HandPointer hp = GameObject.FindObjectOfType<HandPointer>();
        if (hp != null) hp.ActivateHandPointer();
    }

    //An enemy has been destroyed
    void onUnitDestroy(GameObject g)
    {
        if (EnemyWaves.Length > currentWave)
        {
            EnemyWaves[currentWave].RemoveEnemyFromWave(g);
            if (EnemyWaves[currentWave].waveComplete())
            {
                currentWave += 1;
                if (!allWavesCompleted())
                {
                    UpdateAreaColliders();
                }
                else
                {
                    if (_openable != null)
                    {
                        HandPointer hp = GameObject.FindObjectOfType<HandPointer>();
                        if (hp != null) hp.ActivateHandPointer();
                        _openable.Open();
                    }
                    else
                    {
                        StartLevelComplete();
                    }

                }
            }
        }
    }

    //True if all the waves are completed
    bool allWavesCompleted()
    {
        int waveCount = EnemyWaves.Length;
        int waveFinished = 0;

        for (int i = 0; i < waveCount; i++)
        {
            if (EnemyWaves[i].waveComplete()) waveFinished += 1;
        }

        if (waveCount == waveFinished)
            return true;
        else
            return false;
    }

    //Update enemy tactics
    void SetEnemyTactics()
    {
        EnemyManager.SetEnemyTactics();
    }

    //The player can walk through the finish door again before the results show: the level completes only once
    void StartLevelComplete()
    {
        if (_levelCompleteStarted) return;
        _levelCompleteStarted = true;
        StartCoroutine(LevelComplete());
    }

    //Level complete
    IEnumerator LevelComplete()
    {

        HandPointer hp = GameObject.FindObjectOfType<HandPointer>();
        if (hp != null) hp.DeActivateHandPointer();
        //activate slow motion effect
        if (activateSlowMotionOnLastHit)
        {
            CamSlowMotionDelay cmd = Camera.main.GetComponent<CamSlowMotionDelay>();
            if (cmd != null)
            {
                cmd.StartSlowMotionDelay(effectDuration);
                yield return new WaitForSeconds(effectDuration);
            }
        }

        //Timeout before continuing
        yield return new WaitForSeconds(1f);

        //Fade to black
        UIManager UI = GameObject.FindObjectOfType<UIManager>();
        if (UI != null)
        {
            UI.UI_fader.Fade(UIFader.FADE.FadeOut, 2f, 0);
            yield return new WaitForSeconds(2f);
        }

        //Disable players
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        foreach (GameObject p in players)
        {
            Destroy(p);
        }

        _events.Publish(new LevelCompleted { LevelIndex = General.CurrentLevel });

        //Go to next level or show GAMEOVER screen
        if (loadNewLevel)
        {
            if (levelName != "")
                SceneManager.LoadScene(levelName);

        }
        else
        {

            //Show game over screen
            if (UI != null)
            {
                UI.DisableAllScreens();
                UI.ShowMenu("LevelComplete");

                print("LEVEL COMPLETED...");
                _progress.CompleteLevel(General.CurrentLevel);
                // Over the results: Google Play's review sheet, from the mission set in RateUsConfig on, until it has opened once.
                _rateUs.TryShowAtMoment();
            }
        }
    }
}