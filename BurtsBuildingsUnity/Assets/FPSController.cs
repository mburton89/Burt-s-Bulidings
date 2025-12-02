using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class FPSController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float crouchSpeed = 2.5f;
    [SerializeField] private float gravity = -19.81f;
    [SerializeField] private float jumpHeight = 2f;

    [Header("Look Settings")]
    [SerializeField][Range(0.1f, 10f)] private float mouseSensitivity = 2f;
    [SerializeField] private float maxLookAngle = 80f;

    [Header("Crouch Settings")]
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float standHeight = 2f;
    [SerializeField] private float crouchTransitionSpeed = 10f;

    [Header("Ground Check")]
    [SerializeField] private LayerMask groundMask = 1;
    [SerializeField] private float groundCheckDistance = 0.4f;

    [Header("Head Bob (Optional)")]
    [SerializeField] private bool enableHeadBob = true;
    [SerializeField] private float bobFrequency = 8f;
    [SerializeField] private float bobAmplitude = 0.04f;

    // Components
    private CharacterController controller;
    private Camera playerCamera;

    // Movement
    private Vector3 velocity;
    private bool isGrounded;
    private float targetHeight;

    // Look
    private float xRotation = 0f;

    // Jump
    private float coyoteTime = 0.15f;
    private float coyoteTimer;
    private float jumpBufferTime = 0.15f;
    private float jumpBufferTimer;

    // Head bob
    private float bobTimer = 0f;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera == null)
        {
            Debug.LogError("FPSControllerLegacy: No Camera found as child of player!");
            enabled = false;
            return;
        }

        // Initial setup
        targetHeight = standHeight;
        controller.height = standHeight;
        playerCamera.transform.localPosition = new Vector3(0, standHeight / 2f, 0);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleGroundCheck();
        HandleMovementInput();
        HandleLook();
        HandleJump();
        HandleCrouch();
        ApplyMovement();
        if (enableHeadBob) ApplyHeadBob();
    }

    private void HandleGroundCheck()
    {
        isGrounded = Physics.CheckSphere(transform.position, groundCheckDistance, groundMask);
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
            coyoteTimer = coyoteTime;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }
    }

    private void HandleMovementInput()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        Vector2 input = new Vector2(horizontal, vertical).normalized;
        Vector3 moveDirection = transform.right * input.x + transform.forward * input.y;
        controller.Move(moveDirection * (isSprinting() ? sprintSpeed : walkSpeed) * Time.deltaTime);
    }

    private bool isSprinting()
    {
        bool sprintInput = Input.GetKey(KeyCode.LeftShift);
        bool wantsCrouch = Input.GetKey(KeyCode.LeftControl);
        return sprintInput && !wantsCrouch && (Input.GetAxisRaw("Horizontal") != 0 || Input.GetAxisRaw("Vertical") != 0);
    }

    private void HandleLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -maxLookAngle, maxLookAngle);

        playerCamera.transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);
    }

    private void HandleJump()
    {
        if (Input.GetButtonDown("Jump"))
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= Time.deltaTime;

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }

        velocity.y += gravity * Time.deltaTime;
    }

    private void HandleCrouch()
    {
        bool wantsCrouch = Input.GetKey(KeyCode.LeftControl);

        if (wantsCrouch)
        {
            targetHeight = crouchHeight;
        }
        else
        {
            // Check if we can stand up
            float currentHeadHeight = controller.height / 2f;
            float deltaHeadroom = (standHeight - controller.height) / 2f + 0.1f;
            Vector3 rayOrigin = transform.position + Vector3.up * currentHeadHeight;
            if (!Physics.Raycast(rayOrigin, Vector3.up, deltaHeadroom))
            {
                targetHeight = standHeight;
            }
            else
            {
                targetHeight = crouchHeight;
            }
        }
    }

    private void ApplyMovement()
    {
        // Apply vertical velocity
        controller.Move(velocity * Time.deltaTime);

        // Smooth crouch transition
        float targetCamY = targetHeight / 2f;
        controller.height = Mathf.Lerp(controller.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);

        Vector3 camPos = playerCamera.transform.localPosition;
        camPos.y = Mathf.Lerp(camPos.y, targetCamY, crouchTransitionSpeed * Time.deltaTime);
        playerCamera.transform.localPosition = camPos;
    }

    private void ApplyHeadBob()
    {
        float horizSpeed = new Vector2(controller.velocity.x, controller.velocity.z).magnitude;
        bool wantsCrouch = Input.GetKey(KeyCode.LeftControl);

        if (!isGrounded || horizSpeed < 0.1f || wantsCrouch)
        {
            bobTimer = 0f;
            return;
        }

        float speedFactor = horizSpeed / walkSpeed;
        bobTimer += Time.deltaTime * bobFrequency * speedFactor;
        float bobY = Mathf.Sin(bobTimer) * bobAmplitude;

        Vector3 camPos = playerCamera.transform.localPosition;
        camPos.y += bobY;
        playerCamera.transform.localPosition = camPos;
    }

    private void OnDrawGizmosSelected()
    {
        // Ground check sphere
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(transform.position, groundCheckDistance);
    }
}