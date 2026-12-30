using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


public class General : MonoBehaviour {

	public static int CurrentLevel = 0;
	public static float current_music_value;

	// Enter Play Mode Options keep static state between play sessions, so every session starts on the first level
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetState() => CurrentLevel = 0;
	void Start () 
	{
        
	}

	void Update () 
	{
		
	}
    
}
