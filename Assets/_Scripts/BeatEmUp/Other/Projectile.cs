using UnityEngine;
using System.Collections;

[RequireComponent (typeof(Rigidbody))]
[RequireComponent (typeof(Collider))]
public class Projectile : MonoBehaviour {

	public float speed = 10;
	public DIRECTION direction;
	public bool destroyOnHit;
	public GameObject EffectOnSpawn;
	private DamageObject damage;
	private PlayerCombat shooter;
	private Weapon weapon;

	void Start () {
		GetComponent<Rigidbody>().linearVelocity = new Vector2((int)direction * speed, 0);
		GetComponent<Collider>().isTrigger = true;

		//turn projectile to travel direction
		transform.rotation = Quaternion.Euler(0f, (direction == DIRECTION.Right? 180 : 0), 0f);

		//show an effect when this projectile is spawned
		if(EffectOnSpawn) {
			GameObject effect = GameObject.Instantiate(EffectOnSpawn) as GameObject;
			effect.transform.position = transform.position;
		}
	}

	//tell the player that an item is in range
	void OnTriggerEnter(Collider coll) {
		if(coll.CompareTag("Enemy")) {

			//hit a damagable object
			IDamagable<DamageObject> damagableObject = coll.GetComponent(typeof(IDamagable<DamageObject>)) as IDamagable<DamageObject>;
			if(damagableObject != null) {
				EnemyActions enemy = damagableObject as EnemyActions;
				bool landed = enemy != null && enemy.CanBeHit(damage);
				damagableObject.Hit(damage);

				//a projectile wears its weapon out only once
				if(landed && shooter != null) {
					shooter.OnProjectileHit(weapon);
					shooter = null;
				}
				if(destroyOnHit) Destroy(gameObject);
			}
		}
	}

	//sets the weapon this projectile comes from
	public void SetWeapon(Weapon w, PlayerCombat player){
		weapon = w;
		shooter = player;
		damage = w.damageObject;
	}
}
