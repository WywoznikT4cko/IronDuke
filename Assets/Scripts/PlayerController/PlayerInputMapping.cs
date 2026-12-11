using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputMapping : MonoBehaviour
{

    [Header("Input mapping")]

    public InputActionReference moveAction;
    public InputActionReference jumpAction;
    public InputActionReference sprintAction;
    public InputActionReference crouchAction;
    public InputActionReference lookAction;

    private void OnEnable()
    {
        sprintAction.action.Enable();
        moveAction.action.Enable();
        jumpAction.action.Enable();
        crouchAction.action.Enable();
        lookAction.action.Enable();

    }


    private void OnDisable()
    {
        moveAction.action.Disable();
        lookAction.action.Disable();
        jumpAction.action.Disable();
        sprintAction.action.Disable();
        crouchAction.action.Disable();
    }


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
