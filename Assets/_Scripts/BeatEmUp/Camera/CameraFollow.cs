using Cinemachine;
using UnityEngine;

/// <summary>
/// The camera of the fights, on Cinemachine. Two virtual cameras, built here at start: one follows the fight, the other is the
/// close-up of the uppercut, and the CinemachineBrain blends between them. This script only decides where each of them should
/// stand (its anchor) and lets Cinemachine do the damping, the blends and the shakes. All numbers are in the GameCameraConfig.
/// Runs after the fighters have moved and before the CinemachineBrain (100).
/// </summary>
[DefaultExecutionOrder(50)]
public class CameraFollow : MonoBehaviour
{
    private const int FightPriority = 10, IdlePriority = 0, CloseUpPriority = 20;
    private const float MaxStep = 0.1f; // a hitch does not throw the smoothing around

    [SerializeField] private GameCameraConfig _config;

    [Header("Player Targets")]
    public GameObject[] targets = new GameObject[0];

    private Camera _camera;
    private CinemachineBrain _brain;
    private CinemachineVirtualCamera _fightCam, _closeUpCam;
    private CinemachineTransposer _fightBody, _closeUpBody;
    private Transform _rig, _fightAnchor, _closeUpAnchor;
    private CamShake _shake;
    private CamSlowMotionDelay _slowMotion;
    private BoxCollider _area;

    private bool _placed;
    private float _street, _above; // height of the ground under the player, how long they have been above it
    private float _lookAhead, _lookAheadVelocity, _runPull, _runPullVelocity;
    private float _bias, _biasVelocity, _closer, _closerVelocity, _fit, _fitVelocity, _front, _frontVelocity;

    private Transform _attacker, _victim;
    private float _closeUpTime;
    private float _lastCloseUp = float.NegativeInfinity;
    private bool _closeUp;

    public GameCameraConfig Config => _config;

    private void Awake()
    {
        _camera = GetComponentInChildren<Camera>();
        _shake = GetComponentInChildren<CamShake>();
        _slowMotion = GetComponentInChildren<CamSlowMotionDelay>();
        if (_config == null)
        {
            Debug.LogError("No GameCameraConfig on " + name + ", the default numbers are used.", this);
            _config = ScriptableObject.CreateInstance<GameCameraConfig>();
        }

        _brain = _camera.GetComponent<CinemachineBrain>();
        if (_brain == null) _brain = _camera.gameObject.AddComponent<CinemachineBrain>();
        _brain.m_UpdateMethod = CinemachineBrain.UpdateMethod.LateUpdate;
        _brain.m_BlendUpdateMethod = CinemachineBrain.BrainUpdateMethod.LateUpdate;
        _brain.m_IgnoreTimeScale = true; // slow motion slows the fighters down, not the camera

        // Not under this object: it follows the picture itself, see OnCameraUpdated.
        _rig = new GameObject("CAMERA Cinemachine").transform;
        _fightCam = CreateCamera("Fight", FightPriority, out _fightAnchor, out _fightBody);
        _closeUpCam = CreateCamera("Uppercut", IdlePriority, out _closeUpAnchor, out _closeUpBody);
    }

    private void OnEnable() => CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);

    private void OnDisable() => CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);

    private void OnDestroy()
    {
        if (_rig != null) Destroy(_rig.gameObject);
    }

    private void Start() => UpdatePlayerTargets();

    private CinemachineVirtualCamera CreateCamera(string title, int priority, out Transform anchor, out CinemachineTransposer body)
    {
        anchor = new GameObject(title + " Anchor").transform;
        anchor.SetParent(_rig, false);

        var go = new GameObject(title + " Camera");
        go.transform.SetParent(_rig, false);
        var cam = go.AddComponent<CinemachineVirtualCamera>();
        cam.m_Lens = LensSettings.FromCamera(_camera);
        cam.m_StandbyUpdate = CinemachineVirtualCameraBase.StandbyUpdateMode.Never;
        cam.Follow = anchor;
        cam.Priority = priority;

        body = cam.AddCinemachineComponent<CinemachineTransposer>();
        body.m_BindingMode = CinemachineTransposer.BindingMode.WorldSpace;
        body.m_FollowOffset = Vector3.zero;

        var listener = go.AddComponent<CinemachineImpulseListener>();
        listener.m_ApplyAfter = CinemachineCore.Stage.Noise;
        listener.m_ChannelMask = CamShake.Channel;
        listener.m_Gain = 1f;
        listener.m_UseCameraSpace = true;
        return cam;
    }

    private void LateUpdate()
    {
        float step = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
        if (FindPlayer(out Vector3 player, out Vector3 velocity)) UpdateFight(player, velocity, step);
        UpdateCloseUp();
    }

    #region Fight

    private bool FindPlayer(out Vector3 position, out Vector3 velocity)
    {
        position = velocity = Vector3.zero;
        int count = 0;
        foreach (GameObject target in targets)
        {
            if (target == null) continue;
            position += target.transform.position;
            if (target.TryGetComponent(out Rigidbody body)) velocity += body.linearVelocity;
            count++;
        }
        if (count == 0) return false;
        position /= count;
        velocity /= count;
        return true;
    }

    private void UpdateFight(Vector3 player, Vector3 velocity, float step)
    {
        GameCameraConfig.FramingSettings framing = _config.framing;
        GameCameraConfig.FollowSettings follow = _config.follow;
        GameCameraConfig.FightSettings fight = _config.fight;
        float height = SteadyHeight(player.y);
        float halfWidth = HalfWidthPerMeter(framing.fieldOfView);

        // what the enemies around ask for: a smooth weight each, so that nothing jumps as they come and go
        float weights = 0f, strongest = 0f, enemyShift = 0f, front = 0f;
        foreach (GameObject enemy in EnemyManager.activeEnemies)
        {
            float weight = Weight(enemy, player);
            if (weight <= 0f) continue;
            Vector3 offset = enemy.transform.position - player;
            weights += weight;
            strongest = Mathf.Max(strongest, weight);
            enemyShift += offset.x * weight;
            front = Mathf.Max(front, offset.z * weight);
        }
        float bias = weights > 0f ? enemyShift / Mathf.Max(weights, 1f) * fight.enemyBias : 0f;

        // half the width that shows the player and everybody counted
        float reach = strongest > 0f ? Mathf.Abs(bias) + fight.sideMargin : 0f;
        foreach (GameObject enemy in EnemyManager.activeEnemies)
        {
            float weight = Weight(enemy, player);
            if (weight <= 0f) continue;
            reach = Mathf.Max(reach, (Mathf.Abs(enemy.transform.position.x - player.x - bias) + fight.sideMargin) * weight);
        }

        float ahead = Mathf.Clamp(velocity.x * follow.lookAheadTime, -follow.lookAheadMax, follow.lookAheadMax);
        float run = Mathf.InverseLerp(follow.walkSpeed, follow.runSpeed, Mathf.Abs(velocity.x)) * follow.runPullBack;

        Smooth(ref _lookAhead, ahead, ref _lookAheadVelocity, follow.smoothTime, step);
        Smooth(ref _runPull, run, ref _runPullVelocity, follow.smoothTime, step);
        Smooth(ref _bias, bias, ref _biasVelocity, fight.smoothTime, step);
        Smooth(ref _closer, strongest * fight.comeCloser, ref _closerVelocity, fight.smoothTime, step);
        Smooth(ref _front, front, ref _frontVelocity, fight.smoothTime, step);

        float z = framing.restCameraZ + (player.z - framing.restPlayerZ) * framing.depthFollow + _runPull - _closer;
        z = Mathf.Max(z, player.z + _front + framing.minFighterDistance);
        float missing = Mathf.Clamp(player.z + reach / halfWidth - z, 0f, fight.maxFitPullBack);
        Smooth(ref _fit, missing, ref _fitVelocity, fight.smoothTime, step);
        z = Mathf.Clamp(z + _fit, framing.minCameraZ, framing.maxCameraZ);

        float x = ClampX(player.x + _bias + _lookAhead, z, halfWidth, player);
        float y = height + framing.eyeHeight + (z - framing.restCameraZ) * framing.risePerMeter;
        _fightAnchor.position = new Vector3(x, y, z);

        bool pullsBack = z > _fightCam.State.RawPosition.z;
        Vector3 seen = _fightCam.State.RawPosition;
        float toEdge = Mathf.Abs(player.x - seen.x) / Mathf.Max(0.01f, (seen.z - player.z) * halfWidth); // 1 - at the edge
        _fightBody.m_XDamping = Mathf.Lerp(follow.dampingX, Mathf.Min(follow.dampingX, follow.dampingXAtEdge), Mathf.InverseLerp(0.4f, 0.8f, toEdge));
        _fightBody.m_YDamping = follow.dampingY;
        _fightBody.m_ZDamping = pullsBack ? follow.dampingPullBack : follow.dampingComeCloser;
        ApplyLens(_fightCam, framing.fieldOfView);

        if (!_placed)
        {
            _placed = true;
            _fightCam.PreviousStateIsValid = false; // the first picture is in place at once
        }
    }

    private float Weight(GameObject enemy, Vector3 player)
    {
        if (enemy == null || !enemy.activeInHierarchy) return 0f;
        if (enemy.TryGetComponent(out EnemyActions actions) && actions.isDead) return 0f;
        GameCameraConfig.FightSettings fight = _config.fight;
        float distance = Mathf.Abs(enemy.transform.position.x - player.x);
        return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(fight.nearRadius, Mathf.Max(fight.farRadius, fight.nearRadius + 0.01f), distance));
    }

    // Jumps and throws lift the picture only a little, a fall to a lower floor moves it at once.
    private float SteadyHeight(float height)
    {
        GameCameraConfig.FramingSettings framing = _config.framing;
        _above = height > _street + framing.airborneHeight ? _above + Time.deltaTime : 0f;
        if (!_placed || height < _street || _above > framing.newFloorTime) { _street = height; _above = 0f; }
        return _street + (height - _street) * framing.jumpFollow;
    }

    private void Smooth(ref float value, float target, ref float velocity, float time, float step)
    {
        if (!_placed) value = target;
        else if (step > 0f) value = Mathf.SmoothDamp(value, target, ref velocity, time, Mathf.Infinity, step);
    }

    #endregion

    #region Uppercut

    /// <summary>Enough time has passed since the last close-up.</summary>
    public bool CanPlayUppercut => _config.uppercut.enabled && Time.unscaledTime - _lastCloseUp >= _config.uppercut.cooldown;

    /// <summary>The close-up with slow motion: from the moment the uppercut lands. Another one on the way starts it over.</summary>
    public void PlayUppercut(Transform attacker, Transform victim)
    {
        GameCameraConfig.UppercutSettings uppercut = _config.uppercut;
        _attacker = attacker;
        _victim = victim;
        _closeUpTime = 0f;
        _lastCloseUp = Time.unscaledTime;
        if (!_closeUp)
        {
            _closeUp = true;
            // Still on the way back from the last one: it goes on from there instead of jumping to the new place.
            if (!CinemachineCore.Instance.IsLive(_closeUpCam)) _closeUpCam.PreviousStateIsValid = false;
            _brain.m_DefaultBlend = Blend(uppercut.blendIn);
            _closeUpCam.Priority = CloseUpPriority;
        }

        if (_slowMotion != null) _slowMotion.Play(uppercut.timeScale, uppercut.slowTime, uppercut.recoverTime);
        if (_shake != null) _shake.Shake(CameraShakeKind.Uppercut, attacker.position);
    }

    private void UpdateCloseUp()
    {
        GameCameraConfig.UppercutSettings uppercut = _config.uppercut;
        if (_closeUp)
        {
            if (Time.timeScale > 0f) _closeUpTime += Time.unscaledDeltaTime; // waits while the game is paused
            if (_closeUpTime >= uppercut.hold || _attacker == null)
            {
                _closeUp = false;
                _brain.m_DefaultBlend = Blend(uppercut.blendOut);
                _closeUpCam.Priority = IdlePriority;
            }
        }
        if (_attacker == null) return;

        Vector3 player = _attacker.position;
        float shift = 0f, front = player.z, lift = 0f;
        if (_victim != null)
        {
            Vector3 enemy = _victim.position;
            shift = Mathf.Clamp((enemy.x - player.x) * uppercut.enemyBias, -uppercut.maxShift, uppercut.maxShift);
            front = Mathf.Max(front, enemy.z);
            lift = Mathf.Max(0f, enemy.y - _street) * uppercut.flightFollow;
        }

        float fieldOfView = Mathf.Max(5f, _config.framing.fieldOfView + uppercut.fieldOfViewOffset);
        float z = Mathf.Min(front + uppercut.distance, _config.framing.maxCameraZ);
        float x = ClampX(player.x + shift, z, HalfWidthPerMeter(fieldOfView), player);
        _closeUpAnchor.position = new Vector3(x, _street + uppercut.eyeHeight + lift, z);
        _closeUpBody.m_XDamping = _closeUpBody.m_YDamping = _closeUpBody.m_ZDamping = uppercut.damping;
        ApplyLens(_closeUpCam, fieldOfView);
    }

    private static CinemachineBlendDefinition Blend(float time) =>
        new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, time);

    #endregion

    private void ApplyLens(CinemachineVirtualCamera cam, float fieldOfView)
    {
        cam.m_Lens.FieldOfView = fieldOfView;
        cam.transform.rotation = Quaternion.Euler(_config.framing.pitch, 180f, 0f);
    }

    private float HalfWidthPerMeter(float fieldOfView) => Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad) * _camera.aspect;

    private float ClampX(float x, float z, float halfWidth, Vector3 player)
    {
        GameCameraConfig.BoundsSettings bounds = _config.bounds;
        float wider = (z - _config.framing.restCameraZ) * halfWidth * bounds.narrowWithDistance;
        float max = bounds.startX - wider;
        float min = _area != null ? _area.transform.position.x + bounds.areaEdgeOffset + wider : float.NegativeInfinity;
        x = min > max ? (min + max) * 0.5f : Mathf.Clamp(x, min, max);

        // The start of the level lets the player further than the camera, so there it gives way to keep them in the picture.
        // The wall of the area does not: at the end of the level the player walks out through it and the camera stays.
        float reach = Mathf.Max(0f, (z - player.z) * halfWidth - bounds.keepPlayerInside);
        return Mathf.Max(x, player.x - reach);
    }

    // The rain and the ears are children of this object: they go along with the picture.
    private void OnCameraUpdated(CinemachineBrain brain)
    {
        if (brain != _brain) return;
        Transform view = _camera.transform;
        Vector3 position = view.position;
        Quaternion rotation = view.rotation;
        transform.SetPositionAndRotation(position, rotation);
        view.SetPositionAndRotation(position, rotation);
    }

    public void SetRestrictionCollider(BoxCollider area) => _area = area;

    //updates the targets to follow
    public void UpdatePlayerTargets() => targets = GameObject.FindGameObjectsWithTag("Player");
}
