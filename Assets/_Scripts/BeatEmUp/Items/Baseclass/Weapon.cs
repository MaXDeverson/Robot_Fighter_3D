using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Weapon {

	public string weaponName;
	public Sprite icon; //the picture on the weapon panel of the HUD
	public GameObject playerHandPrefab;
	public GameObject WeaponEndState; // a gameobject that visually represent the end state of this weapon (e.g. a broken club, or empty gun)
	public int timesToUse = 1;
	public DEGENERATETYPE degenerateType; //on use: every use counts (a thrown knife), on hit: only a use that has hit an enemy counts (a club, a gun)

	public DamageObject damageObject;
	[Header("Sound Effects")]
	public string useSound = "";
	public string breakSound = "";

	//the number of uses the weapon had when it was picked up
	public int FullUses { get; private set; }

	//the weapon in the hands of a player: it wears out and holds the spawned hand prefab, the original stays as it is
	public Weapon Equip(GameObject player){
		Weapon weapon = (Weapon)MemberwiseClone();
		weapon.FullUses = timesToUse;
		weapon.damageObject = damageObject.Copy();
		weapon.damageObject.inflictor = player;
		return weapon;
	}

	public void useWeapon(){
		timesToUse = Mathf.Max(timesToUse-1, 0);
	}

	public void BreakWeapon(){
		if(WeaponEndState) {
			GameObject g = GameObject.Instantiate(WeaponEndState) as GameObject;
			g.transform.position = playerHandPrefab.transform.position;
		}
	}
}

public enum DEGENERATETYPE {
	DEGENERATEONUSE,
	DEGENERATEONHIT,
}
