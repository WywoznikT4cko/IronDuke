using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using static UnityEditor.Searcher.SearcherWindow.Alignment;

public class BasePlayerController : MonoBehaviour
{

    public PlayerInputMapping inputMapping;

    [Header("Movement modes settings")] // TODO: sort xpp

    public float baseMoveSpeed = 10.0f;
    public float crouchMoveSpeed = 5.0f;
    public float sprintMoveSpeed = 15.0f;
    public float jumpHeight = 10.0f;
    public float airControl = 1.0f;
    public float crouchingHeight = 1.0f;
    public float airborneSpeedOffset = 0.7f;


    [Header("Player states and movement modes")]

    public PlayerStates playerState = PlayerStates.GROUNDED;
    public MovementModes movementMode = MovementModes.NONE;
    public enum PlayerStates
    {
        GROUNDED,
        AIRBORNE,
    };

    public enum MovementModes // no clue whether all of those are necessary? just basic fpp mechanics
    {
        NONE,
        CROUCH,
        SPRINT
    }

    [Header("Miscellaneous")]

    public float gravity = -20.0f;
    public Transform cameraTransform;

    private float standingCameraY;
    private Vector3 baseCameraTransform; // maybe move those to camera control handler?

    private float currentMoveSpeed = 10.0f;
    private CharacterController controller;
    private Vector3 currentVelocity;
    private float baseStandingHeight;
    private Vector3 baseStandingCenter;


    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        standingCameraY = cameraTransform.localPosition.y;
        baseCameraTransform = cameraTransform.localPosition;

        baseStandingHeight = controller.height;
        baseStandingCenter = controller.center;

    }


    private void OnEnable()
    {
        ConnectInputEvents();
        
    }

    void ConnectInputEvents()
    {
        inputMapping.sprintAction.action.started += OnSprintInputPressed;

        inputMapping.sprintAction.action.canceled += OnSprintInputCancelled;

        inputMapping.jumpAction.action.started += OnJumpInputPressed;

        inputMapping.crouchAction.action.started += OnCrouchInputHold;
        inputMapping.crouchAction.action.canceled += OnCrouchInputCancelled;

    }



    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        StateMachine();
    }


    private void ChangeState(PlayerStates newState)
    {
        if (playerState == newState)
            return;

        playerState = newState;
    }

    private void ChangeMovementMode(MovementModes newMode) // TODO: lerp this shit to smooth out the movement
    {
        movementMode = newMode;

        switch (movementMode)
        {
            case MovementModes.NONE:
                currentMoveSpeed = baseMoveSpeed;
                break;

            case MovementModes.CROUCH:
                handleCrouching();

                break;

            case MovementModes.SPRINT:
                currentMoveSpeed = sprintMoveSpeed;
                break;

        }

    }

    private void StateMachine()
    {
        switch (playerState)
        {
            case PlayerStates.GROUNDED:
                HandleGrounded();
                break;

            case PlayerStates.AIRBORNE:
                HandleAirborne();
                break;
        }
    }


    void handleCrouching()
    {
        currentMoveSpeed = crouchMoveSpeed;


        float height = crouchingHeight;

        float drop = baseStandingHeight - height;

        Vector3 cameraPosition = cameraTransform.localPosition;
        cameraPosition.y = standingCameraY - drop;
        cameraTransform.localPosition = cameraPosition;

        controller.height = crouchingHeight;
        controller.center = baseStandingCenter - Vector3.up * (baseStandingHeight - height) / 2f;

    }
    void HandleGrounded()
    {
        Vector2 moveInput = inputMapping.moveAction.action.ReadValue<Vector2>();
        Vector3 moveDirection = (transform.right * moveInput.x + transform.forward * moveInput.y).normalized;

        Vector3 horizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);

        if (controller.isGrounded)
        {
            horizontal = moveDirection * currentMoveSpeed;
        }

        currentVelocity.x = horizontal.x;
        currentVelocity.z = horizontal.z;

        HandleGravity();

        controller.Move(currentVelocity * Time.deltaTime);


        if (!controller.isGrounded)
        {
            ChangeState(PlayerStates.AIRBORNE);
        }

    }





    void HandleAirborne()
    {
        Vector2 moveInput = inputMapping.moveAction.action.ReadValue<Vector2>();
        Vector3 moveDirection = (transform.right * moveInput.x + transform.forward * moveInput.y).normalized;
        Vector3 horizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);

        currentVelocity.x = horizontal.x;
        currentVelocity.z = horizontal.z;

        if (moveInput != Vector2.zero)
        {
            float airSpeed = Mathf.Max(horizontal.magnitude, currentMoveSpeed * airborneSpeedOffset);
            horizontal = Vector3.MoveTowards(horizontal, moveDirection * airSpeed, airControl * Time.deltaTime);

            currentVelocity.x = horizontal.x;
            currentVelocity.z = horizontal.z;
        }

        currentVelocity.y += gravity * Time.deltaTime;

        controller.Move(currentVelocity * Time.deltaTime);

        if (controller.isGrounded)
        {
            ChangeState(PlayerStates.GROUNDED);
        }

    }

    private void HandleGravity()
    {
        if (controller.isGrounded && currentVelocity.y < 0f)
            currentVelocity.y = -2f;

        currentVelocity.y += gravity * Time.deltaTime;
    }


    void OnSprintInputPressed(InputAction.CallbackContext context)
    {
        ChangeMovementMode(MovementModes.SPRINT);

    }

    void OnSprintInputCancelled(InputAction.CallbackContext context)
    {

        ChangeMovementMode(MovementModes.NONE);
    }

    void OnJumpInputPressed(InputAction.CallbackContext context) // TODO: coyote time, jump buffering, corner correction?
    {
        if (!controller.isGrounded)
        {
            return;
        }

        currentVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
    }

    void OnCrouchInputHold(InputAction.CallbackContext context)
    {
        ChangeMovementMode(MovementModes.CROUCH);

    }


    void OnCrouchInputCancelled(InputAction.CallbackContext context) // TODO: raycast up to determine if the player can actually stand up
    {
        ChangeMovementMode(MovementModes.NONE);


        controller.height = baseStandingHeight;
        controller.center = baseStandingCenter;
        cameraTransform.localPosition = baseCameraTransform;

    }
}
