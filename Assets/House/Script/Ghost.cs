using System.Collections.Generic;
using UnityEngine;

public enum GhostType
{
    Wanderer,     // fast, notices the player only when they are fairly close
    Stalker,      // slow, but always knows where the player is
    Poltergeist,  // roams and hurls furniture around to get in the player's way
}

/// <summary>
/// A ghost. It floats between rooms (through walls), sneaks up on the player to
/// scare them (PlayerFear), then retreats and comes back later. Poltergeists also
/// shove furniture towards the player. The player banishes a ghost by holding
/// "interact" on it; while that happens the ghost can't move.
/// HouseContentSpawner randomises the type and stats of every ghost.
/// </summary>
public class Ghost : MonoBehaviour, IInteractable
{
    [Header("Exorcism")]
    public float exorciseDuration = 3f;

    [Header("Look")]
    public float bobHeight = 0.2f;
    public float bobSpeed = 1.5f;

    [Header("Behaviour (randomised per ghost)")]
    public GhostType type = GhostType.Wanderer;
    public float moveSpeed = 2.6f;
    public float detectRange = 9f;
    public float scareDistance = 1.8f;
    public float scareCooldown = 10f;
    public float scareAmount = 18f;

    [Header("Poltergeist")]
    public float furnitureCooldown = 7f;
    public float furnitureRange = 8f;     // player must be this close for the ghost to act
    public float furnitureReach = 6f;     // furniture must be this close to the ghost
    public float throwImpulse = 45f;

    private enum State { Roam, Chase, Flee }

    private HouseConditionTracker _tracker;
    private int _index = -1;
    private List<Vector3> _waypoints;
    private List<Rigidbody> _furniture;

    private State _state = State.Roam;
    private Vector3 _pos;
    private Vector3 _target;
    private Vector3 _baseScale;
    private float _bobPhase;
    private float _progress;
    private float _lastHeldTime = -100f;
    private float _pauseUntil;
    private float _fleeUntil;
    private float _nextScareTime;
    private float _nextFurnitureTime;
    private AudioSource _voice;
    private float _voicePitch = 1f;
    private float _nextVoiceTime;

    public void Init(HouseConditionTracker tracker, List<Vector3> waypoints, List<Rigidbody> furniture, int index = -1)
    {
        _tracker = tracker;
        _index = index;
        _tracker.RegisterGhost();

        _waypoints = waypoints;
        _furniture = furniture;

        _pos = transform.position;
        _baseScale = transform.localScale;
        _bobPhase = Random.value * 10f;

        // Positional voice: louder when the ghost is close.
        _voice = gameObject.AddComponent<AudioSource>();
        GameAudio.ConfigureGhostSource(_voice);
        _voicePitch = Random.Range(0.9f, 1.1f);
        _nextVoiceTime = Time.time + Random.Range(2f, 8f);

        // Grace period so the player isn't attacked the moment the house loads.
        _nextScareTime = Time.time + Random.Range(6f, 14f);
        _nextFurnitureTime = Time.time + Random.Range(4f, Mathf.Max(4.1f, furnitureCooldown));

        PickRoamTarget();
    }

    private void Update()
    {
        // A ghost that is being exorcised stands still.
        if (Time.time >= _nextVoiceTime) PlayVoice();

        bool frozen = Time.time - _lastHeldTime < 0.3f;
        if (!frozen) Think(Time.deltaTime);

        // Shrinks as the exorcism progresses, so the player sees it working.
        float t = Mathf.Clamp01(_progress / exorciseDuration);
        transform.localScale = _baseScale * Mathf.Lerp(1f, 0.5f, t);

        float yOffset = Mathf.Sin(Time.time * bobSpeed + _bobPhase) * bobHeight;
        transform.position = _pos + Vector3.up * yOffset;
    }

    // AI

    private void Think(float dt)
    {
        var player = PlayerFear.Instance;
        bool hasPlayer = player != null;
        Vector3 playerPos = hasPlayer ? player.transform.position : _pos;
        float dist = hasPlayer ? Flat(playerPos - _pos).magnitude : float.MaxValue;

        switch (_state)
        {
            case State.Roam:
                if (hasPlayer && Time.time >= _nextScareTime && dist <= detectRange)
                {
                    _state = State.Chase;
                    PlayVoice();
                    break;
                }

                if (Time.time >= _pauseUntil)
                {
                    MoveToward(_target, moveSpeed, dt);
                    if (Flat(_target - _pos).sqrMagnitude < 0.25f)
                        PickRoamTarget();
                }
                break;

            case State.Chase:
                if (!hasPlayer || dist > detectRange * 1.5f)
                {
                    _state = State.Roam;
                    PickRoamTarget();
                    break;
                }

                MoveToward(playerPos, moveSpeed * 1.25f, dt);

                if (dist <= scareDistance)
                {
                    player.Scare(scareAmount);
                    _nextScareTime = Time.time + scareCooldown * Random.Range(0.8f, 1.2f);
                    _fleeUntil = Time.time + Random.Range(3f, 5f);
                    _target = FarthestWaypointFrom(playerPos);
                    _state = State.Flee;
                }
                break;

            case State.Flee:
                MoveToward(_target, moveSpeed * 1.1f, dt);
                if (Time.time >= _fleeUntil || Flat(_target - _pos).sqrMagnitude < 0.25f)
                {
                    _state = State.Roam;
                    PickRoamTarget();
                }
                break;
        }

        if (type == GhostType.Poltergeist && hasPlayer)
            TryMoveFurniture(playerPos, dist);
    }

    private void TryMoveFurniture(Vector3 playerPos, float distToPlayer)
    {
        if (_furniture == null || Time.time < _nextFurnitureTime) return;
        if (distToPlayer > furnitureRange) return;

        Rigidbody best = null;
        float bestSqr = furnitureReach * furnitureReach;
        foreach (var rb in _furniture)
        {
            if (rb == null) continue;
            float sqr = Flat(rb.position - _pos).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = rb;
            }
        }

        _nextFurnitureTime = Time.time + furnitureCooldown * Random.Range(0.7f, 1.3f);
        if (best == null) return;

        Vector3 dir = Flat(playerPos - best.position);
        if (dir.sqrMagnitude < 0.01f)
            dir = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));

        dir = (dir.normalized + Vector3.up * 0.15f).normalized;
        best.AddForce(dir * throwImpulse, ForceMode.Impulse);
        GameAudio.PlayFurnitureThrow(best.position);
        best.AddTorque(Vector3.up * Random.Range(-5f, 5f), ForceMode.Impulse);

        // A flying sofa nearby startles the player a little.
        var player = PlayerFear.Instance;
        if (player != null && Flat(player.transform.position - best.position).sqrMagnitude < 16f)
            player.Scare(6f);
    }

    private void PlayVoice()
    {
        _nextVoiceTime = Time.time + GameAudio.GhostVoiceInterval();
        var clip = GameAudio.GhostVoiceClip(type);
        if (clip == null || _voice == null) return;

        _voice.pitch = _voicePitch;
        _voice.PlayOneShot(clip, GameAudio.GhostVolume);
    }

    private void MoveToward(Vector3 target, float speed, float dt)
    {
        target.y = _pos.y;
        _pos = Vector3.MoveTowards(_pos, target, speed * dt);
    }

    private void PickRoamTarget()
    {
        _pauseUntil = Time.time + Random.Range(0.3f, 1.5f);

        if (_waypoints == null || _waypoints.Count == 0)
        {
            _target = _pos;
            return;
        }

        Vector3 w = _waypoints[Random.Range(0, _waypoints.Count)];
        _target = w + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f));
    }

    private Vector3 FarthestWaypointFrom(Vector3 from)
    {
        if (_waypoints == null || _waypoints.Count == 0) return _pos;

        Vector3 best = _waypoints[0];
        float bestSqr = -1f;
        foreach (var w in _waypoints)
        {
            float sqr = Flat(w - from).sqrMagnitude;
            if (sqr > bestSqr)
            {
                bestSqr = sqr;
                best = w;
            }
        }
        return best;
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    // IInteractable

    public string GetPrompt() => "Удерживайте E, чтобы изгнать призрака";

    public void OnInteractStart(PlayerInteractor interactor)
    {
        _lastHeldTime = Time.time;
    }

    public void OnInteractHeld(PlayerInteractor interactor, float deltaTime)
    {
        _lastHeldTime = Time.time;
        _progress += deltaTime;
        if (_progress < exorciseDuration) return;

        GameAudio.PlayGhostBanished(transform.position);
        if (_tracker != null) _tracker.ReportGhostExorcised(_index);
        Destroy(gameObject);
    }

    public void OnInteractCanceled(PlayerInteractor interactor) { }
}
