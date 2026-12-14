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

    [Header("Movement smoothing")]
    public float groundAcceleration = 60.0f;
    public float groundDeceleration = 80.0f;
    public float speedChangeRate = 30.0f;
    public float crouchTransitionSpeed = 10.0f;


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
    public LayerMask ceilingMask;

    private float standingCameraY;
    private Vector3 baseCameraTransform; // maybe move those to camera control handler?

    private float currentMoveSpeed = 10.0f;
    private CharacterController controller;
    private Vector3 currentVelocity;
    private float baseStandingHeight;
    private Vector3 baseStandingCenter;

    private float targetMoveSpeed;
    private float targetHeight;
    private Vector3 groundVelocity;


    private bool sprintHeld = false;
    private bool crouchHeld = false;



    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        standingCameraY = cameraTransform.localPosition.y;
        baseCameraTransform = cameraTransform.localPosition;

        baseStandingHeight = controller.height;
        baseStandingCenter = controller.center;

        targetMoveSpeed = baseMoveSpeed;
        currentMoveSpeed = baseMoveSpeed;
        targetHeight = baseStandingHeight;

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
        UpdateMovementMode();
        currentMoveSpeed = Mathf.MoveTowards(currentMoveSpeed, targetMoveSpeed, speedChangeRate * Time.deltaTime); //movement speed jump smoothing
        
        UpdateCrouchHeight();
        StateMachine();
    }


    private void ChangeState(PlayerStates newState)
    {
        if (playerState == newState)
            return;

        playerState = newState;
    }

    private void ChangeMovementMode(MovementModes newMode)
    {
        movementMode = newMode;

        switch (movementMode)
        {
            case MovementModes.NONE:
                targetMoveSpeed = baseMoveSpeed;
                targetHeight = baseStandingHeight;
                break;

            case MovementModes.CROUCH:
                targetHeight = crouchingHeight;
                handleCrouching();

                break;

            case MovementModes.SPRINT:
                targetMoveSpeed = sprintMoveSpeed;
                targetHeight = baseStandingHeight;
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


    void UpdateMovementMode()
    {
        bool wantsCrouch = false;

        if (crouchHeld)
        {
            wantsCrouch = true;

        }
        else if (movementMode == MovementModes.CROUCH){

            if (!CanStandUp())
            {

                wantsCrouch = true;
            }
        }

        MovementModes desiredMovementMode;

        if (wantsCrouch)
        {
            desiredMovementMode = MovementModes.CROUCH;
        }
        else if (sprintHeld)
        {
            desiredMovementMode = MovementModes.SPRINT;
        }
        else
        {
            desiredMovementMode = MovementModes.NONE;
        }

        if (desiredMovementMode != movementMode)
        {

            ChangeMovementMode(desiredMovementMode);
        }
    }


    void handleCrouching()
    {
        targetMoveSpeed = crouchMoveSpeed;

/*
        float height = crouchingHeight;

        float drop = baseStandingHeight - height;

        Vector3 cameraPosition = cameraTransform.localPosition;
        cameraPosition.y = standingCameraY - drop;
        cameraTransform.localPosition = cameraPosition;

        controller.height = crouchingHeight;
        controller.center = baseStandingCenter - Vector3.up * (baseStandingHeight - height) / 2f;
*/

    }

    void UpdateCrouchHeight()
    {
        float height = Mathf.MoveTowards(controller.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);
        float drop = baseStandingHeight - height;

        controller.height = height;
        controller.center = baseStandingCenter - Vector3.up * drop / 2f;

        Vector3 camPos = cameraTransform.localPosition;
        camPos.y = standingCameraY - drop;
        cameraTransform.localPosition = camPos;
    }



    void HandleGrounded()
    {
        Vector2 moveInput = inputMapping.moveAction.action.ReadValue<Vector2>();
        Vector3 moveDirection = (transform.right * moveInput.x + transform.forward * moveInput.y).normalized;

        Vector3 targetVelocity = moveDirection * currentMoveSpeed;

        Vector3 horizontal = new Vector3(currentVelocity.x, 0f, currentVelocity.z);

        float rate = moveInput == Vector2.zero ? groundDeceleration : groundAcceleration;


        groundVelocity = Vector3.MoveTowards(groundVelocity, targetVelocity, rate * Time.deltaTime);


       /* if (controller.isGrounded)
        {
            horizontal = moveDirection * currentMoveSpeed;
        }
       */

        currentVelocity.x = groundVelocity.x;
        currentVelocity.z = groundVelocity.z;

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
        sprintHeld = true;
        //ChangeMovementMode(MovementModes.SPRINT);

    }



    // ARE INPUTS HELD?? //

    void OnSprintInputCancelled(InputAction.CallbackContext context)
    {
        sprintHeld = false;
       // ChangeMovementMode(MovementModes.NONE);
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
        crouchHeld = true;
        //ChangeMovementMode(MovementModes.CROUCH);

    }


    void OnCrouchInputCancelled(InputAction.CallbackContext context)
    {

        crouchHeld = false;

        /*if (!CanStandUp()) 
        {
            Debug.Log("Ceiling cast failed!");
            return;
        }

        ChangeMovementMode(MovementModes.NONE);


        targetHeight = baseStandingHeight;
        //controller.center = baseStandingCenter;
        cameraTransform.localPosition = baseCameraTransform;
        */

    }

    private bool CanStandUp()
    {
        float raycastRadius = controller.radius * 0.95f;

        Vector3 feet = transform.position + baseStandingCenter - Vector3.up * (baseStandingHeight / 2f);
        Vector3 bottom = feet + Vector3.up * (controller.radius + 0.05f);
        Vector3 top = feet + Vector3.up * (baseStandingHeight - controller.radius);

        return !Physics.CheckCapsule(bottom, top, raycastRadius, ceilingMask, QueryTriggerInteraction.Ignore);
    }

}
