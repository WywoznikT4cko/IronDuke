using UnityEngine;
using UnityEngine.InputSystem;

public class BasePlayerCameraControl : MonoBehaviour
{
    public PlayerInputMapping inputMapping;

    public float mouseSensitivity = .5f;
    public Transform playerCamera;

    private float xRotation;



    void Start()
    {
        
    }

    void Update()
    {
        Look();
    }

    void Look()
    {
        Vector2 mouseInput = inputMapping.lookAction.action.ReadValue<Vector2>();

        float mouseX = mouseInput.x * mouseSensitivity;
        float mouseY = mouseInput.y * mouseSensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        transform.Rotate(Vector3.up * mouseX);

    }


}
