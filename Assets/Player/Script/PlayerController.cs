using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float walkSpeed = 2.15f;
    [SerializeField] private float rotationSpeed = 12f;
    [Tooltip("Extra yaw (degrees) applied to the character so a model that faces the wrong way ends up facing its movement direction. Model looks turned LEFT of the movement -> positive value; turned RIGHT -> negative. Set 0 once the model itself is fixed.")]
    [SerializeField] private float modelYawOffset = 0f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Camera")]
    [SerializeField] private CinemachineOrbitalFollow orbitalFollow;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float gamepadSensitivity = 120f;

    private Rigidbody rb;

    private Vector2 moveInput;
    private Vector2 lookInput;

    private bool jumpRequested;

    private Transform visual;

    static PhysicsMaterial slide;
    void Awake()
    {
        if(orbitalFollow)
        {
            var orbits=orbitalFollow.Orbits;
            orbits.Center.Radius=2.84f;
            orbits.Center.Height=1.66f;
            orbits.Top.Height=3.05f;
            orbits.Top.Radius=1.42f;
            orbits.Bottom.Radius=1.83f;
            orbitalFollow.Orbits=orbits;
        }
    }

    public static void ConfigureBody(Rigidbody body,Transform feet)
    {
        if(!slide) slide=new PhysicsMaterial("Player slide"){
            staticFriction=0,dynamicFriction=0,bounciness=0,
            frictionCombine=PhysicsMaterialCombine.Minimum,
            bounceCombine=PhysicsMaterialCombine.Minimum
        };
        var capsule=body.GetComponent<CapsuleCollider>();
        capsule.radius=.39f;
        capsule.sharedMaterial=slide;
        if(feet && feet.TryGetComponent(out SphereCollider helper)) helper.enabled=false;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
    }

    private void OnEnable()
    {
        rb = GetComponent<Rigidbody>();
        ConfigureBody(rb,groundCheck);

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        // The capsule is symmetrical. Only the animated child needs to turn.
        rb.constraints |= RigidbodyConstraints.FreezeRotation;
        var animator = GetComponentInChildren<Animator>();
        visual = animator ? animator.transform : null;
    }

    // Input System

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    public void OnLook(InputValue value)
    {
        lookInput = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed && !LobbyChat.Typing)
        {
            jumpRequested = true;
        }
    }

    // Physics

    private void FixedUpdate()
    {
        if(PauseMenu.IsPaused || LobbyChat.Typing || Workshop.Blocked){jumpRequested=false;rb.linearVelocity=Vector3.up*rb.linearVelocity.y;return;}
        HandleMovement();
        if(Moving.Holding)jumpRequested=false;else HandleJump();
    }

    private void HandleMovement()
    {
        Transform cameraTransform = Camera.main.transform;

        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 direction =
            forward * moveInput.y +
            right * moveInput.x;

        direction = Vector3.ClampMagnitude(direction, 1f);

        Vector3 velocity = rb.linearVelocity;

        bool sprint = Keyboard.current?.leftShiftKey.isPressed == true ||
                      Keyboard.current?.rightShiftKey.isPressed == true ||
                      Gamepad.current?.leftStickButton.isPressed == true;
        float speed = Moving.Holding?1.45f:(sprint ? moveSpeed : walkSpeed) * FearSpeedMultiplier();
        velocity.x = direction.x * speed;
        velocity.z = direction.z * speed;

        rb.linearVelocity = velocity;
    }

    private float FearSpeedMultiplier()
    {
        return PlayerFear.Instance != null ? PlayerFear.Instance.SpeedMultiplier : 1f;
    }

    private void FaceTravelDirection()
    {
        if (!visual || Time.deltaTime <= 0f) return;
        Vector3 travel = rb.linearVelocity;
        travel.y = 0f;
        if (travel.sqrMagnitude < 0.0025f) return;

        float yaw = Mathf.Atan2(travel.x, travel.z) * Mathf.Rad2Deg + modelYawOffset;
        float next = Mathf.MoveTowardsAngle(visual.eulerAngles.y, yaw,
            rotationSpeed * Mathf.Rad2Deg * Time.deltaTime);
        visual.rotation = Quaternion.Euler(0f, next, 0f);
    }

    private void HandleJump()
    {
        if (!jumpRequested)
            return;

        jumpRequested = false;

        if (!IsGrounded())
            return;

        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;
        rb.linearVelocity = velocity;

        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
    }

    void Update(){
        if(Keyboard.current?.spaceKey.wasPressedThisFrame==true && !Workshop.Blocked && !LobbyChat.Typing && !PauseMenu.IsPaused)
            jumpRequested=true;
    }
    public bool IsGrounded()
    {
        if(rb.linearVelocity.y>.15f)return false;
        var b=GetComponent<CapsuleCollider>().bounds;
        float radius=Mathf.Clamp(groundCheckRadius,.1f,b.extents.x*.9f);
        foreach(var hit in Physics.SphereCastAll(b.center,radius,Vector3.down,b.extents.y-radius+.09f,
            groundLayer.value | LayerMask.GetMask("Walls","Default"),QueryTriggerInteraction.Ignore)){
            if(hit.rigidbody!=rb && !hit.transform.IsChildOf(transform) && hit.normal.y>.55f)return true;
        }
        return false;
    }

    // Camera

    private void LateUpdate()
    {
        FaceTravelDirection();
        HandleCamera();
    }


    private void HandleCamera()
    {
        if (orbitalFollow == null)
            return;

        if (PauseMenu.IsPaused || LobbyChat.Typing || Workshop.Shopping || Time.timeScale == 0f)
            return;

        if (Mouse.current != null && Mouse.current.delta.IsActuated())
        {
            orbitalFollow.HorizontalAxis.Value +=
                lookInput.x * mouseSensitivity * GameSettings.CameraSensitivity;

            orbitalFollow.VerticalAxis.Value -=
                lookInput.y * mouseSensitivity * GameSettings.CameraSensitivity;
        }
        else
        {
            orbitalFollow.HorizontalAxis.Value +=
                lookInput.x * gamepadSensitivity * GameSettings.CameraSensitivity * Time.deltaTime;

            orbitalFollow.VerticalAxis.Value -=
                lookInput.y * gamepadSensitivity * GameSettings.CameraSensitivity * Time.deltaTime;
        }
    }

}
