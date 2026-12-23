using System.Collections.Generic;
using UnityEngine;

public enum GhostType
{
    Wanderer,     // appears at a distance (out of view if possible) and rushes at the player
    Stalker,      // appears right behind the player and creeps closer
    Poltergeist,  // hurls furniture, sometimes from nowhere, sometimes while visible
}

/// <summary>
/// A haunting ghost. It is invisible and untouchable most of the time. After a
/// random wait it suddenly appears near the player (preferably outside the
/// camera view), tries to scare them, lingers for a few seconds and vanishes.
/// While it is visible the player can banish it by holding "interact" on it;
/// the ghost can't move or leave during that. If it vanishes first, the
/// exorcism progress is lost.
/// HouseContentSpawner randomises the type and timings of every ghost.
/// </summary>
public class Ghost : MonoBehaviour, IInteractable
{
    [Header("Exorcism")]
    public float exorciseDuration = 3f;

    [Header("Look")]
    public float bobHeight = 0.2f;
    public float bobSpeed = 1.5f;

    [Header("Haunting (randomised per ghost)")]
    public GhostType type = GhostType.Wanderer;
    [Tooltip("Seconds the ghost stays hidden between appearances (random between min and max).")]
    public float hiddenMin = 20f;
    public float hiddenMax = 40f;
    [Tooltip("Seconds it stays visible once it has appeared.")]
    public float lifetime = 9f;
    [Tooltip("How far from the player it appears.")]
    public float appearMin = 4f;
    public float appearMax = 6f;
    public float moveSpeed = 4f;
    public float scareDistance = 1.6f;
    public float scareAmount = 18f;
    [Tooltip("After scaring the player it hangs around this long before vanishing - the window to banish it.")]
    public float lingerAfterScare = 4f;
    [Tooltip("Half the usable width of a room; set by the spawner.")]
    public float roomHalfSize = 4f;

    [Header("Poltergeist")]
    public float furnitureCooldown = 3.5f;
    public float furnitureReach = 8f;     // furniture this close to the player can be thrown
    public float throwImpulse = 45f;

    private enum State { Hidden, Visible }

    private HouseConditionTracker _tracker;
    private int _index = -1;
    private List<Vector3> _waypoints;
    private List<Rigidbody> _furniture;

    private Renderer _renderer;
    private Collider _collider;
    private AudioSource _voice;
    private float _voicePitch = 1f;

    private State _state = State.Hidden;
    private Vector3 _pos;
    private Vector3 _baseScale;
    private float _bobPhase;
    private float _progress;
    private float _lastHeldTime = -100f;
    private float _stateUntil;          // Hidden: when to appear. Visible: when to start vanishing.
    private float _scaleFactor;         // 0 = invisible, 1 = fully there (pop in / shrink away)
    private bool _vanishing;
    private bool _scared;
    private float _nextFurnitureTime;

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

        _renderer = GetComponent<Renderer>();
        _collider = GetComponent<Collider>();

        // Positional voice: louder when the ghost is close.
        _voice = gameObject.AddComponent<AudioSource>();
        GameAudio.ConfigureGhostSource(_voice);
        _voicePitch = Random.Range(0.9f, 1.1f);

        // Invisible until its first visit, which comes late so the player can start cleaning in peace.
        SetPresent(false);
        _state = State.Hidden;
        _stateUntil = Time.time + Random.Range(hiddenMin, hiddenMax) + 10f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        bool frozen = Time.time - _lastHeldTime < 0.3f;

        if (_state == State.Hidden) HiddenTick();
        else VisibleTick(dt, frozen);

        UpdateVisuals(dt);
    }

    // Hidden: waiting for the next haunting

    private void HiddenTick()
    {
        if (Time.time < _stateUntil) return;

        var player = PlayerFear.Instance;
        if (player == null)
        {
            _stateUntil = Time.time + 2f;
            return;
        }

        // Poltergeists often just send a piece of furniture flying out of nowhere.
        if (type == GhostType.Poltergeist && Random.value < 0.5f && ThrowFurniture())
        {
            _stateUntil = Time.time + Random.Range(hiddenMin, hiddenMax) * 0.5f;
            return;
        }

        if (!TryManifest(player))
            _stateUntil = Time.time + 3f;
    }

    private bool TryManifest(PlayerFear player)
    {
        Vector3 playerPos = player.transform.position;
        Vector3 roomCenter = NearestWaypoint(playerPos);

        var cam = Camera.main;
        float baseYaw = cam != null ? cam.transform.eulerAngles.y : player.transform.eulerAngles.y;

        // Pick a spot in the player's room, preferably one they can't see right now.
        bool found = false;
        bool bestOutOfView = false;
        Vector3 best = Vector3.zero;

        for (int i = 0; i < 16; i++)
        {
            float angle = type == GhostType.Stalker
                ? baseYaw + 180f + Random.Range(-50f, 50f)      // right behind the camera
                : Random.Range(0f, 360f);
            float dist = Random.Range(appearMin, appearMax);

            Vector3 candidate = playerPos + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * dist;
            candidate.y = _pos.y;

            if (!InsideRoom(candidate, roomCenter)) continue;

            bool outOfView = !IsInView(cam, candidate);
            if (!found || (outOfView && !bestOutOfView))
            {
                best = candidate;
                found = true;
                bestOutOfView = outOfView;
            }
            if (outOfView) break;
        }

        if (!found) return false;

        _pos = best;
        transform.position = _pos;
        _progress = 0f;
        _scaleFactor = 0f;
        _scared = false;
        _vanishing = false;
        _stateUntil = Time.time + lifetime * Random.Range(0.85f, 1.15f);
        _nextFurnitureTime = Time.time + 0.8f;
        _state = State.Visible;
        SetPresent(true);

        PlayVoice();
        player.Scare(6f);   // a small startle, too weak to trigger the big stinger
        return true;
    }

    // Visible: scaring the player, can be banished

    private void VisibleTick(float dt, bool frozen)
    {
        if (frozen)
        {
            // Being banished: it can't move or leave, and grabbing it while it fades rescues it.
            _vanishing = false;
            _stateUntil = Mathf.Max(_stateUntil, Time.time + 1f);
            return;
        }

        if (_vanishing) return;

        var player = PlayerFear.Instance;
        if (player != null)
        {
            Vector3 playerPos = player.transform.position;

            if (type == GhostType.Poltergeist)
            {
                if (Time.time >= _nextFurnitureTime)
                {
                    _nextFurnitureTime = Time.time + furnitureCooldown * Random.Range(0.8f, 1.2f);
                    ThrowFurniture();
                }
            }
            else if (!_scared)
            {
                MoveToward(playerPos, moveSpeed, dt);

                if (Flat(playerPos - _pos).magnitude <= scareDistance)
                {
                    _scared = true;
                    player.Scare(scareAmount);
                    PlayVoice();
                    _stateUntil = Time.time + lingerAfterScare;   // the window to banish it
                }
            }
        }

        if (Time.time >= _stateUntil)
            _vanishing = true;
    }

    private bool ThrowFurniture()
    {
        var player = PlayerFear.Instance;
        if (player == null || _furniture == null) return false;

        Vector3 playerPos = player.transform.position;

        Rigidbody best = null;
        float bestSqr = furnitureReach * furnitureReach;
        foreach (var rb in _furniture)
        {
            if (rb == null) continue;
            float sqr = Flat(rb.position - playerPos).sqrMagnitude;
            if (sqr < 2.25f || sqr >= bestSqr) continue;   // not something that is right on top of the player
            bestSqr = sqr;
            best = rb;
        }

        if (best == null) return false;

        Vector3 dir = (Flat(playerPos - best.position).normalized + Vector3.up * 0.15f).normalized;
        best.AddForce(dir * throwImpulse, ForceMode.Impulse);
        best.AddTorque(Vector3.up * Random.Range(-5f, 5f), ForceMode.Impulse);
        GameAudio.PlayFurnitureThrow(best.position);

        // A flying sofa nearby startles the player a little.
        if (bestSqr < 25f) player.Scare(6f);
        return true;
    }

    // Visuals / helpers

    private void UpdateVisuals(float dt)
    {
        if (_state == State.Hidden) return;

        float target = _vanishing ? 0f : 1f;
        float rate = target > _scaleFactor ? 1f / 0.12f : 1f / 0.4f;   // pops in fast, fades away slowly
        _scaleFactor = Mathf.MoveTowards(_scaleFactor, target, rate * dt);

        float exorcised = 1f - 0.5f * Mathf.Clamp01(_progress / exorciseDuration);
        transform.localScale = _baseScale * _scaleFactor * exorcised;

        float yOffset = Mathf.Sin(Time.time * bobSpeed + _bobPhase) * bobHeight;
        transform.position = _pos + Vector3.up * yOffset;

        if (_vanishing && _scaleFactor <= 0f)
            Hide();
    }

    private void Hide()
    {
        _state = State.Hidden;
        _vanishing = false;
        _progress = 0f;     // a ghost that got away heals completely
        SetPresent(false);
        _stateUntil = Time.time + Random.Range(hiddenMin, hiddenMax);
    }

    private void SetPresent(bool present)
    {
        if (_renderer != null) _renderer.enabled = present;
        if (_collider != null) _collider.enabled = present;
    }

    private void PlayVoice()
    {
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

    private Vector3 NearestWaypoint(Vector3 from)
    {
        if (_waypoints == null || _waypoints.Count == 0) return from;

        Vector3 best = _waypoints[0];
        float bestSqr = float.MaxValue;
        foreach (var w in _waypoints)
        {
            float sqr = Flat(w - from).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                best = w;
            }
        }
        return best;
    }

    private bool InsideRoom(Vector3 point, Vector3 roomCenter)
    {
        return Mathf.Abs(point.x - roomCenter.x) <= roomHalfSize && Mathf.Abs(point.z - roomCenter.z) <= roomHalfSize;
    }

    private static bool IsInView(Camera cam, Vector3 point)
    {
        if (cam == null) return false;
        Vector3 v = cam.WorldToViewportPoint(point);
        return v.z > 0f && v.x > -0.05f && v.x < 1.05f && v.y > -0.05f && v.y < 1.05f;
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
