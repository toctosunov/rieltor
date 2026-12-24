using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float rotationSpeed = 12f;
    [Tooltip("Extra yaw (degrees) applied to the character so a model that faces the wrong way ends up facing its movement direction. Model looks turned LEFT of the movement -> positive value; turned RIGHT -> negative. Set 0 once the model itself is fixed.")]
    [SerializeField] private float modelYawOffset = 45f;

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

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotationX |
                         RigidbodyConstraints.FreezeRotationZ;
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
        if (value.isPressed)
        {
            jumpRequested = true;
        }
    }

    // Physics

    private void FixedUpdate()
    {
        HandleMovement();
        HandleRotation();
        HandleJump();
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

        velocity.x = direction.x * moveSpeed * FearSpeedMultiplier();
        velocity.z = direction.z * moveSpeed * FearSpeedMultiplier();

        rb.linearVelocity = velocity;
    }

    private float FearSpeedMultiplier()
    {
        return PlayerFear.Instance != null ? PlayerFear.Instance.SpeedMultiplier : 1f;
    }

    private void HandleRotation()
    {
        Vector3 direction = new Vector3(
            moveInput.x,
            0f,
            moveInput.y
        );

        if (direction.sqrMagnitude < 0.01f)
        {
            // Y rotation isn't frozen (we need it free to turn the player),
            // so physics contacts (standing against a wall/floor collider)
            // can impart a small residual angular velocity that otherwise
            // never gets cancelled while there's no move input, making the
            // character slowly spin in place. Stop that here.
            rb.angularVelocity = Vector3.zero;
            return;
        }

        Transform cameraTransform = Camera.main.transform;

        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;

        forward.y = 0f;
        right.y = 0f;

        forward.Normalize();
        right.Normalize();

        Vector3 moveDirection =
            forward * moveInput.y +
            right * moveInput.x;

        if (moveDirection.sqrMagnitude < 0.01f)
            return;

        Quaternion targetRotation =
            Quaternion.LookRotation(moveDirection) * Quaternion.Euler(0f, modelYawOffset, 0f);

        Quaternion rotation = Quaternion.Slerp(
            rb.rotation,
            targetRotation,
            rotationSpeed * Time.fixedDeltaTime
        );

        rb.MoveRotation(rotation);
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

    private bool IsGrounded()
    {
        if (groundCheck == null)
            return false;

        return Physics.CheckSphere(
            groundCheck.position,
            groundCheckRadius,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );
    }

    // Camera

    private void LateUpdate()
    {
        HandleCamera();
    }


    private void HandleCamera()
    {
        if (orbitalFollow == null)
            return;

        if (Time.timeScale == 0f)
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
