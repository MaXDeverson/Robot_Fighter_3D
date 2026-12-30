using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class audio_pause : MonoBehaviour
{
    [Inject] private SettingsManager _settings;

    // Start is called before the first frame update
    void Start()
    {
        this.gameObject.GetComponent<AudioSource>().volume = _settings.MusicVolume;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
