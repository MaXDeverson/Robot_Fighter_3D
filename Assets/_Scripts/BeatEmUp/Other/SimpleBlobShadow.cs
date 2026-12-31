using UnityEngine;

//Keeps the fake blob shadow of a unit flat on the ground, however high the unit jumps, falls or gets knocked up.
//The shadow only copies the horizontal position of the unit. Its height always comes from the ground below.
public class SimpleBlobShadow : MonoBehaviour {

	public Transform FollowBone; //what the shadow stays under. When empty: the hips of the character, or the parent for objects without a humanoid rig
	public float Yoffset = 0.01f; //height above the ground, prevents z-fighting with the asphalt
	public LayerMask GroundLayerMask;
	public bool followTerrainRotation = true;

	private const float rayStartHeight = 1f; //start above the bone, so that the ground is also found when the unit lies on it
	private const float rayDist = 50f; //long enough for the falls between the floors of a level

	private MeshRenderer meshRenderer;
	private Quaternion flatRotation;

	void Awake(){
		meshRenderer = GetComponent<MeshRenderer>();
		flatRotation = transform.localRotation;
		if (FollowBone == null) FollowBone = FindFollowBone();
	}

	Transform FindFollowBone(){
		Transform unit = transform.parent;
		if (unit == null) return null;

		Animator animator = unit.GetComponentInChildren<Animator>();
		Transform hips = animator != null && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
		return hips != null ? hips : unit;
	}

	//after the animation and the movement of this frame, otherwise the shadow would lag behind
	void LateUpdate(){
		if (FollowBone == null) return;

		RaycastHit hit;
		bool hasGround = Physics.Raycast(FollowBone.position + Vector3.up * rayStartHeight, Vector3.down, out hit, rayDist, GroundLayerMask, QueryTriggerInteraction.Ignore);

		//no shadow above a pit
		if (meshRenderer.enabled != hasGround) meshRenderer.enabled = hasGround;
		if (!hasGround) return;

		Quaternion slope = followTerrainRotation ? Quaternion.FromToRotation(Vector3.up, hit.normal) : Quaternion.identity;
		transform.SetPositionAndRotation(hit.point + Vector3.up * Yoffset, slope * flatRotation);
	}
}
