using Unity.Cinemachine;
using UnityEngine;

// This script controls the movement of a third-person character, including walking, running, jumping, and gravity manipulation.
[RequireComponent(typeof(TPPlayerInputController))]
public class TPMovementController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField]
    [Tooltip("The base movement speed of the character in meters per second.")]
    private float Speed = 1.0f; // meters per second

    [SerializeField]
    [Tooltip("How quickly the character accelerates to the target speed in meters per second squared")]
    private float acceleration = 10f; // how quickly the character accelerates to the target speed

    [Tooltip("The force applied when the character jumps. Higher values will result in higher jumps.")]
    [SerializeField] private float jumpForce = 8f; 

    [Tooltip("The amount of control the player has over their movement while in the air. Higher values will allow for more mid-air direction changes, while lower values will make the character feel more floaty and less responsive in the air.")]
    [SerializeField] private float airControl = 2f;

    [SerializeField]
    [Tooltip("Determines vertical velocity when player is in the air")]
    private float gravityStrength = 20f; 


    [Space(10)]

    [SerializeField]
    private Rigidbody rigidBody;

    [SerializeField] private LayerMask groundLayer;

    [Tooltip("The radius of the sphere used to check for ground contact. Adjust this value based on the size of your character and the desired sensitivity of ground detection.")]
    [SerializeField] private float groundProbeRadius = 0.28f;
 
    [SerializeField] private Transform groundCheckPosition;

    [SerializeField]
    private CinemachineCamera cinemachineCamera;

    [SerializeField]
    private Transform characterMesh;
    private TPPlayerInputController playerInput;

    [Space(10)]
    [Header("Lashing Settings")]

    [SerializeField]
    private StormlightSystemManager stormlightSystem;

    [SerializeField]
    [Tooltip("Stormlight cost paid to begin a lash.")]
    private float lashingStartCost = 5f;

    [SerializeField]
    [Tooltip("Stormlight drained every second while the player remains lashed and airborne.")]
    private float lashingDrainPerSecond = 1f;

    private float rotationSpeed = 5f;
    private float horizontalInput;
    private float verticalInput;
    private bool isSprinting;
    private Vector3 horizontalVelocity;
    private Vector3 targetVelocity;
    private float currentSpeed;
    private Vector3 verticalVelocity;
    Vector3 targetGravityDirection = Vector3.down;
    private Animator playerAnimator;
    private Vector3 gravityDirection = Vector3.down;
    private Vector3 defaultGravityDirection = Vector3.down;
    private bool isChangingGravity = false;
    private bool isMaintainingLash = false;

    // animation IDs
    private int animIDSpeed;
    private int animIDJump;
    private int animIDFreeFall;
    private bool isGrounded;
    private bool isJumpRequested = false;
    private bool isLashingActive = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        playerAnimator = GetComponentInChildren<Animator>();
        if (playerAnimator != null)
        {
            playerAnimator.SetLayerWeight(0, 1);
            GenerateAnimationParameters();
        }
        else
        {
            Debug.LogError("Animator component not found on the player. Please add an Animator component.");
        }
        playerInput = GetComponent<TPPlayerInputController>();
    }

    void GenerateAnimationParameters()
    {
        animIDSpeed = Animator.StringToHash("Speed");
        animIDJump = Animator.StringToHash("Jump");
        animIDFreeFall = Animator.StringToHash("FreeFall");
    }

    // Update is called once per frame
    void Update()
    {
        if (playerInput == null)
        {
            Debug.LogError("TPPlayerInputController component not found. Please add a TPPlayerInputController component to the player.");
            return;
        }

        horizontalInput = playerInput.HorizontalInput;
        verticalInput = playerInput.VerticalInput;
        isSprinting = playerInput.SprintHeld;
        isLashingActive = stormlightSystem.lashingActive;
        currentSpeed = isSprinting ? Speed * 2.0f : Speed;

        if (playerInput.JumpPressed)
        {
            Debug.Log("Jump requested");
            isJumpRequested = true;
            playerInput.ConsumeJumpPressed();
        }

        isChangingGravity = gravityDirection != targetGravityDirection;

        if (playerAnimator)
        {
            if (isGrounded)
            {
                playerAnimator.SetBool(animIDJump, false);
            }

            playerAnimator.SetBool(animIDFreeFall, !isGrounded && Vector3.Dot(verticalVelocity, gravityDirection) > 0f);
            playerAnimator.SetFloat(animIDSpeed, horizontalVelocity.magnitude);
        }

        VisualizeGravityDirection();
    }

    void FixedUpdate()
    {
        isGrounded = IsGrounded();
        HandleLashingInput();
        HandleJump();
        UpdateLashingDrain();
        gravityDirection = Vector3.Slerp(gravityDirection, targetGravityDirection, Time.fixedDeltaTime * 5f).normalized; // smoothly transition gravity direction
        isChangingGravity = gravityDirection != targetGravityDirection;
        AlignToGravity();
        HandleMovement();
        // apply gravity manually to be able to manipulate gravity direction and strength
        rigidBody.linearVelocity = horizontalVelocity + verticalVelocity;
    }

    private bool IsGrounded()
    {
        return Physics.CheckSphere(groundCheckPosition.position, groundProbeRadius, groundLayer, QueryTriggerInteraction.Ignore);
    }

    private void AlignToGravity()
    {
        // Calculate the rotation needed to align the character's up direction with the gravity direction
        Quaternion targetRotation = Quaternion.FromToRotation(transform.up, -gravityDirection) * transform.rotation;
        // Smoothly rotate the character towards the target rotation
        rigidBody.MoveRotation(Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));
    }

    private void HandleJump()
    {
        if (!isJumpRequested || !isGrounded)
        {
            //Debug.Log("Jump not executed. isJumpRequested: " + isJumpRequested + ", isGrounded: " + isGrounded);
            return;
        }
        Debug.Log("Executing jump");
        verticalVelocity = -gravityDirection * jumpForce;

        if (playerAnimator != null)
        {
            playerAnimator.SetBool(animIDJump, true);
        }
    }

    private void HandleLashingInput()
    {
        if (isChangingGravity)
        {
            return;
        }
        if (isLashingActive)
        {
            TryApplyLashing(characterMesh.transform.forward, "Gravity forward");
        }
    }

    void OnDrawGizmosSelected()
    {
        bool isGrounded = IsGrounded();
        Gizmos.color = isGrounded ? new Color(0f, 1f, 0f, 0.35f) : new Color(1f, 0f, 0f, 0.35f);
        Gizmos.DrawSphere(groundCheckPosition.position, groundProbeRadius);
    }

    void VisualizeGravityDirection()
    {
        // Draw a line in the Scene view to visualize the gravity direction
        Debug.DrawLine(transform.position, transform.position + gravityDirection * 2f, Color.blue);
    }

    private void UpdateLashingDrain()
    {
        if (targetGravityDirection != defaultGravityDirection && !stormlightSystem.CanConsume(lashingDrainPerSecond * Time.fixedDeltaTime))
        {
            isMaintainingLash = false;
            targetGravityDirection = defaultGravityDirection;
            return;
        }

        if (!isMaintainingLash)
        {
            return;
        }

        if (isGrounded && gravityDirection == targetGravityDirection)
        {
            isMaintainingLash = false;
            return;
        }

        float drainAmount = lashingDrainPerSecond * Time.fixedDeltaTime;
        if (drainAmount <= 0f)
        {
            return;
        }

        if (!stormlightSystem.TryConsume(drainAmount))
        {
            isMaintainingLash = false;
            targetGravityDirection = defaultGravityDirection;
            Debug.Log("Stormlight depleted. Lashing ended.");
        }
    }

    private void TryApplyLashing(Vector3 direction, string debugLabel)
    {
        Vector3 snappedDirection = GetSnappedDirection(direction);

        if (gravityDirection == snappedDirection)
        {
            isLashingActive = false;
            return;
        }

        if (!stormlightSystem.TryConsume(lashingStartCost))
        {
            Debug.Log("Not enough Stormlight to lash.");
            isMaintainingLash = false;
            targetGravityDirection = defaultGravityDirection;
            return;
        }

        //Debug.Log(debugLabel + " : " + direction);
        targetGravityDirection = snappedDirection;
        isMaintainingLash = true;
    }

    Vector3 GetSnappedDirection(Vector3 input)
    {
        input.Normalize();

        float absX = Mathf.Abs(input.x);
        float absY = Mathf.Abs(input.y);
        float absZ = Mathf.Abs(input.z);

        if (absX > absY && absX > absZ)
            return new Vector3(Mathf.Sign(input.x), 0, 0);

        if (absZ > absX && absZ > absY)
            return new Vector3(0, 0, Mathf.Sign(input.z));

        return new Vector3(0, Mathf.Sign(input.y), 0);
    }

    void HandleMovement()
    {
        // get camera forward and right vectors
        Vector3 camForward = cinemachineCamera.transform.forward;
        Vector3 camRight = cinemachineCamera.transform.right;
        camForward = Vector3.ProjectOnPlane(camForward, gravityDirection).normalized; // project onto plane defined by gravity direction
        camRight = Vector3.ProjectOnPlane(camRight, gravityDirection).normalized; // project onto plane defined by gravity direction
        // calculate input direction relative to camera orientation 
        Vector3 inputDirection = camForward * verticalInput + camRight * horizontalInput;
        inputDirection = Vector3.ClampMagnitude(inputDirection, 1f);

        targetVelocity = inputDirection * currentSpeed;

        if (inputDirection.sqrMagnitude > 0.01f)
        {
            // Rotate character to face movement direction
            Quaternion targetRotation = Quaternion.LookRotation(inputDirection, -gravityDirection);
            characterMesh.rotation = Quaternion.Slerp(characterMesh.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }

        if (!isJumpRequested && isGrounded)
        {
            // If grounded, allow full control and reset vertical velocity
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, acceleration * Time.fixedDeltaTime);
            verticalVelocity = gravityDirection * 2f; // small downward force to keep the character grounded (prevents floating)
        }
        else
        {
            // If in the air, allow limited control and apply air resistance
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, airControl * Time.fixedDeltaTime); // reduce horizontal velocity in air (simulate air resistance)
            verticalVelocity += gravityStrength * Time.fixedDeltaTime * gravityDirection;
            isJumpRequested = false;
        }
    }
}

