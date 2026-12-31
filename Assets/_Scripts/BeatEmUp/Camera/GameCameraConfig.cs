using System;
using UnityEngine;

public enum CameraShakeKind
{
    Hit,
    Uppercut,
    PlayerFall,
    EnemyFall,
    PlayerDeath,
    EnemyDeath,
}

/// <summary>
/// Everything that can be tuned about the camera of the fights: how it follows and frames the fighters, the close-up of the
/// uppercut, slow motion and the shakes. Read every frame, so changes made in Play Mode are seen at once (and are kept).
/// The camera looks along -Z: a bigger Z is nearer to the viewer.
/// </summary>
[CreateAssetMenu(fileName = "GameCameraConfig", menuName = "Game/Camera Config")]
public sealed class GameCameraConfig : ScriptableObject
{
    [Serializable]
    public sealed class FramingSettings
    {
        [Tooltip("Vertical field of view, degrees.")]
        [Range(10f, 60f)] public float fieldOfView = 24.3f;
        [Tooltip("How far the camera looks down, degrees.")]
        [Range(-10f, 30f)] public float pitch = 1.95f;
        [Tooltip("Height of the camera over the street, m.")]
        public float eyeHeight = 1.41f;
        [Tooltip("The camera rises by this for every metre it is pulled back from the Rest Camera Z.")]
        public float risePerMeter = 0.05f;

        [Header("Depth")]
        [Tooltip("Z of the camera while the player stands at the Rest Player Z.")]
        public float restCameraZ = 6.2f;
        [Tooltip("Z of the player at the start of a level.")]
        public float restPlayerZ = -1.5f;
        [Tooltip("How much of the player's movement in depth the camera repeats: 0 - none, 1 - all of it.")]
        [Range(0f, 1f)] public float depthFollow = 0.35f;
        [Tooltip("The camera never comes nearer than this to the front fighter, m. This is what keeps a fighter near the " +
                 "camera from being cut off: raise it for more air around the fighter.")]
        [Min(1f)] public float minFighterDistance = 7.3f;
        [Tooltip("Limits of the camera Z, whatever the rest asks for. The painted street ends at Z 4.8.")]
        public float minCameraZ = 4.8f;
        public float maxCameraZ = 9f;

        [Header("Height")]
        [Tooltip("How much of a jump or a throw the camera follows.")]
        [Range(0f, 1f)] public float jumpFollow = 0.3f;
        [Tooltip("A player higher than this over the street is in the air, m.")]
        [Min(0f)] public float airborneHeight = 0.4f;
        [Tooltip("After this long above the street, s, that height is taken for a new floor.")]
        [Min(0f)] public float newFloorTime = 2.5f;
    }

    [Serializable]
    public sealed class BoundsSettings
    {
        [Tooltip("The camera does not go further to the start of the level (bigger X) than this.")]
        public float startX = 12f;
        [Tooltip("Distance the camera keeps from the wall that closes the area of the wave, m.")]
        public float areaEdgeOffset = 1.9f;
        [Tooltip("How much the limits narrow when the camera pulls back and sees more: 1 - the edge of the picture stays in place.")]
        [Range(0f, 1f)] public float narrowWithDistance = 1f;
        [Tooltip("At the start of the level the player stays at least this far from the edge of the picture, m, even past Start X. The end of the level always stops the camera.")]
        [Min(0f)] public float keepPlayerInside = 0.7f;
    }

    [Serializable]
    public sealed class FollowSettings
    {
        [Header("Damping, s: about the time to catch up. Smaller is stiffer")]
        [Min(0f)] public float dampingX = 0.8f;
        [Tooltip("The same, when the player gets near the edge of the picture: thrown away by a hit, for one.")]
        [Min(0f)] public float dampingXAtEdge = 0.2f;
        [Min(0f)] public float dampingY = 1.2f;
        [Tooltip("When the camera has to back off from a fighter. Keep it short, so that the fighter is not cut off meanwhile.")]
        [Min(0f)] public float dampingPullBack = 0.45f;
        [Tooltip("When the camera comes back nearer.")]
        [Min(0f)] public float dampingComeCloser = 1.6f;

        [Header("Movement of the player")]
        [Tooltip("The camera looks this many seconds of movement ahead of the player.")]
        [Min(0f)] public float lookAheadTime = 0.16f;
        [Min(0f)] public float lookAheadMax = 0.9f;
        [Tooltip("The camera pulls back by this when the player runs, m.")]
        public float runPullBack = 0.45f;
        [Tooltip("Speed that counts as walking and as a full run, m/s.")]
        public float walkSpeed = 3f;
        public float runSpeed = 6f;
        [Tooltip("Smoothing of the look ahead and of the run pull back, s.")]
        [Min(0.01f)] public float smoothTime = 0.4f;
    }

    [Serializable]
    public sealed class FightSettings
    {
        [Tooltip("Enemies nearer than this to the player count fully, m...")]
        [Min(0f)] public float nearRadius = 2.5f;
        [Tooltip("...and those further than this do not count at all.")]
        [Min(0.1f)] public float farRadius = 4.5f;
        [Tooltip("How far the picture moves from the player to the enemies nearby: 0 - not at all, 1 - centred on the enemies.")]
        [Range(0f, 1f)] public float enemyBias = 0.35f;
        [Tooltip("The camera comes closer by this in a fight, m. The Min Fighter Distance still holds.")]
        public float comeCloser = 0.5f;
        [Tooltip("Room kept between a counted fighter and the edge of the picture, m.")]
        [Min(0f)] public float sideMargin = 0.9f;
        [Tooltip("At most this much is the camera pulled back to fit everybody, m.")]
        [Min(0f)] public float maxFitPullBack = 1.4f;
        [Tooltip("Smoothing as enemies come, go and fall, s.")]
        [Min(0.01f)] public float smoothTime = 0.45f;
    }

    [Serializable]
    public sealed class UppercutSettings
    {
        public bool enabled = true;
        [Tooltip("Which hits of the punch combo it is, counted from 0. The uppercut is the third one, 2, and the last one, 5.")]
        public int[] comboSteps = { 2, 5 };
        [Tooltip("No new close-up sooner than this after the last one began, s. The uppercuts between hit without it.")]
        [Min(0f)] public float cooldown = 4f;
        [Tooltip("On: when the uppercut lands on an enemy. Off: as soon as the uppercut starts, even if it misses.")]
        public bool onlyWhenItLands = true;
        public bool shout = true;

        [Header("Close-up (real time, not slowed down)")]
        [Tooltip("Coming in, s.")]
        [Min(0f)] public float blendIn = 0.3f;
        [Tooltip("From the hit to the start of going back, s.")]
        [Min(0f)] public float hold = 1f;
        [Tooltip("Going back, s.")]
        [Min(0f)] public float blendOut = 0.7f;
        [Tooltip("Distance to the front one of the two, m.")]
        [Min(1f)] public float distance = 5.9f;
        [Tooltip("Height of the camera over the street, m.")]
        public float eyeHeight = 1.3f;
        [Tooltip("Added to the field of view, degrees. Negative is a stronger zoom.")]
        public float fieldOfViewOffset = 0f;
        [Tooltip("Between the player (0) and the enemy (1).")]
        [Range(0f, 1f)] public float enemyBias = 0.5f;
        [Tooltip("The picture does not leave the player further than this after the flying enemy, m.")]
        [Min(0f)] public float maxShift = 0.9f;
        [Tooltip("How much of the flight of the enemy the camera follows upwards.")]
        [Range(0f, 1f)] public float flightFollow = 0.1f;
        [Tooltip("Damping of the close-up, s.")]
        [Min(0f)] public float damping = 0.6f;

        [Header("Slow motion (real time)")]
        [Range(0.05f, 1f)] public float timeScale = 0.3f;
        [Min(0f)] public float slowTime = 0.7f;
        [Tooltip("Smooth return to the normal speed, s.")]
        [Min(0f)] public float recoverTime = 0.35f;
    }

    [Serializable]
    public sealed class SlowMotionSettings
    {
        [Tooltip("Speed of the game during the short freeze of a heavy kick and at the end of a level.")]
        [Range(0.01f, 1f)] public float timeScale = 0.08f;
        [Tooltip("Length of the freeze of a heavy kick, real s.")]
        [Min(0f)] public float heavyHitTime = 0.2f;
        [Tooltip("Smooth return to the normal speed, real s.")]
        [Min(0f)] public float recoverTime = 0.06f;
    }

    [Serializable]
    public sealed class Shake
    {
        public bool enabled = true;
        [Tooltip("Biggest shift of the camera, m. The picture is about 3 m high.")]
        [Min(0f)] public float amplitude;
        [Min(0.01f)] public float duration;
        [Tooltip("X - sideways (to a random side), Y - vertically.")]
        public Vector2 direction;

        public Shake(float amplitude, float duration, float x, float y)
        {
            this.amplitude = amplitude;
            this.duration = duration;
            direction = new Vector2(x, y);
        }
    }

    [Serializable]
    public sealed class ShakeSettings
    {
        [Tooltip("Strength of all shakes. 0 turns them off.")]
        [Min(0f)] public float strength = 1f;
        [Tooltip("The shift over the length of a shake, both from 0 to 1.")]
        public AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0f, 14f, 14f), new Keyframe(0.1f, 1f, 0f, 0f), new Keyframe(0.27f, -0.55f, 0f, 0f),
            new Keyframe(0.45f, 0.35f, 0f, 0f), new Keyframe(0.62f, -0.18f, 0f, 0f), new Keyframe(0.79f, 0.08f, 0f, 0f),
            new Keyframe(1f, 0f, 0f, 0f));
        [Tooltip("Shakes up to this far from the middle of the picture are at full strength, m...")]
        [Min(0f)] public float fullDistance = 3f;
        [Tooltip("...and further than this are not felt.")]
        [Min(0.1f)] public float maxDistance = 8f;
        [Tooltip("Shakes of one kind closer in time than this do not add up, s: several enemies falling at once.")]
        [Min(0f)] public float minInterval = 0.08f;

        [Header("Kinds")]
        public Shake hit = new Shake(0.03f, 0.25f, 1f, 0.6f);
        public Shake uppercut = new Shake(0.07f, 0.35f, 0.4f, 1f);
        public Shake playerFall = new Shake(0.18f, 0.5f, 0.25f, -1f);
        public Shake enemyFall = new Shake(0.13f, 0.45f, 0.25f, -1f);
        public Shake playerDeath = new Shake(0.2f, 0.6f, 0.25f, -1f);
        public Shake enemyDeath = new Shake(0.11f, 0.45f, 0.25f, -1f);

        [Header("When the body reaches the ground in the death animation, s")]
        [Min(0f)] public float playerDeathDelay = 1.65f;
        [Min(0f)] public float enemyDeathDelay = 1.6f;

        public Shake Get(CameraShakeKind kind)
        {
            switch (kind)
            {
                case CameraShakeKind.Uppercut: return uppercut;
                case CameraShakeKind.PlayerFall: return playerFall;
                case CameraShakeKind.EnemyFall: return enemyFall;
                case CameraShakeKind.PlayerDeath: return playerDeath;
                case CameraShakeKind.EnemyDeath: return enemyDeath;
                default: return hit;
            }
        }
    }

    public FramingSettings framing = new FramingSettings();
    public BoundsSettings bounds = new BoundsSettings();
    public FollowSettings follow = new FollowSettings();
    public FightSettings fight = new FightSettings();
    public UppercutSettings uppercut = new UppercutSettings();
    public SlowMotionSettings slowMotion = new SlowMotionSettings();
    public ShakeSettings shake = new ShakeSettings();
}
