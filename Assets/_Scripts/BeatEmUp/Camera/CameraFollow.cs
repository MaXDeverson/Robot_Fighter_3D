using System.Collections.Generic;
using UnityEngine;

public class CameraFollow : MonoBehaviour {

	public Vector3 MiddlePosition;

	[Header ("Player Targets")]
	public GameObject[] targets;

	[Header ("Follow Settings")]
	public float distanceToTarget = 10; // The distance to the target
	public float heightOffset = -2; // the height offset of the camera relative to it's target
	public float viewAngle = -6; //a downwards rotation
	public Vector3 AdditionalOffset; //any additional offset
	public bool FollowZAxis; //enable or disable the camera following the z axis

	[Header ("Damp Settings")]
	public float DampX = 3f;
	public float DampY = 2f;
	public float DampZ = 3f;

	[Header ("View Area")]
	public float MinLeft;
	//public float MaxRight { get; set; }

	[Header ("Wave Area collider")]
	public bool UseWaveAreaCollider;
	private BoxCollider _currentAreaCollider { get; set; }
	public float AreaColliderViewOffset;
	private bool firstFrameActive;
	private float _street, _above; // height of the ground under the targets, how long they have been above it


	void Start(){
		UpdatePlayerTargets();
		firstFrameActive = true;
	}

	void  LateUpdate () {
		if (targets.Length > 0){
			MiddlePosition = Vector3.zero;

			if(targets.Length == 1){

				//follow a single target
				if(targets[0] != null) MiddlePosition = targets[0].transform.position;

			} else {

				//find center position between multiple targets
				int count = 0;
				for(int i=0; i<targets.Length; i++){
					if(targets[i]){
						MiddlePosition += targets[i].transform.position;
						count ++;
					}
				}
				MiddlePosition = MiddlePosition / count;
			}

			//initial values
			float currentX = transform.position.x;
			float currentY = transform.position.y;
			float currentZ = transform.position.z;

			//Damp X
			currentX = Mathf.Lerp(currentX, MiddlePosition.x, DampX * Time.deltaTime);

			//DampY
			MiddlePosition.y = SteadyHeight(MiddlePosition.y);
			currentY = Mathf.Lerp(currentY, MiddlePosition.y - heightOffset, DampY * Time.deltaTime);

			//DampZ
			if (FollowZAxis) { 
				currentZ = Mathf.Lerp (currentZ, MiddlePosition.z + distanceToTarget, DampZ * Time.deltaTime);
			} else {
				currentZ = distanceToTarget;
			}

			//set values for 1st frame (No damping)
			if(firstFrameActive){ 
				firstFrameActive = false;
				currentX = MiddlePosition.x;
				currentY = MiddlePosition.y - heightOffset;
				currentZ = FollowZAxis? (MiddlePosition.z + distanceToTarget) : distanceToTarget;
			}

            //Set cam position
            transform.position = new Vector3(Mathf.Clamp(currentX, _currentAreaCollider.transform.position.x + AreaColliderViewOffset, MinLeft), currentY, currentZ) + AdditionalOffset;
   //         if (_currentAreaCollider == null) UseWaveAreaCollider = false;
			//if (!UseWaveAreaCollider) {
			//	transform.position = new Vector3 (Mathf.Clamp (currentX, MaxRight, MinLeft), currentY, currentZ) + AdditionalOffset;
			//} else {
			//	transform.position = new Vector3 (Mathf.Clamp (currentX, _currentAreaCollider.transform.position.x + AreaColliderViewOffset, MinLeft), currentY, currentZ) + AdditionalOffset;
			//}

			//Set cam rotation
			transform.rotation = new Quaternion(0,180f,viewAngle,0);
		}
	}

	// Jumps and throws lift the picture only a little, a fall to a lower floor moves it at once.
	private float SteadyHeight(float height)
	{
		_above = height > _street + 0.4f ? _above + Time.deltaTime : 0f;
		if (firstFrameActive || height < _street || _above > 2.5f) { _street = height; _above = 0f; }
		return _street + (height - _street) * 0.3f;
	}

	public void SetRestrictionCollider(BoxCollider collider) 
	{ 
		_currentAreaCollider = collider;
	}
	//updates the targets to follow
	public void UpdatePlayerTargets(){
		targets = GameObject.FindGameObjectsWithTag ("Player");
	}
}