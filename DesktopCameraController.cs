using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DSG.VR
{
    /// <summary>
    /// Simple first-person camera for desktop mode (no headset).
    /// Look: hold the right mouse button and move the mouse, or use the arrow keys (handy on a trackpad).
    /// Move: W A S D. Left click presses menu buttons.
    /// Put this on the rig root; the camera is a child at eye height.
    /// </summary>
    public class DesktopCameraController : MonoBehaviour
    {
        public Transform cameraTransform;
        public float moveSpeed = 1.5f;          // metres per second (walking pace)
        public float mouseSensitivity = 0.15f;  // degrees per pixel
        public float keyTurnSpeed = 90f;        // degrees per second for arrow keys
        public float maxPitch = 80f;

        float pitch;

        void OnEnable()
        {
            if (cameraTransform == null)
            {
                var cam = GetComponentInChildren<Camera>(true);
                if (cam) cameraTransform = cam.transform;
            }
        }

        void Update()
        {
            Vector2 look = Vector2.zero;  // x = yaw, y = pitch (degrees this frame)
            Vector2 move = Vector2.zero;  // x = strafe, y = forward
            float dt = Time.deltaTime;

#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            if (mouse != null && mouse.rightButton.isPressed)
                look += mouse.delta.ReadValue() * mouseSensitivity;
            if (kb != null)
            {
                move.x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
                move.y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
                look.x += ((kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.leftArrowKey.isPressed ? 1f : 0f)) * keyTurnSpeed * dt;
                look.y += ((kb.upArrowKey.isPressed ? 1f : 0f) - (kb.downArrowKey.isPressed ? 1f : 0f)) * keyTurnSpeed * dt;
            }
#else
            if (Input.GetMouseButton(1))
                look += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3f;
            move.x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            move.y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            look.x += ((Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f)) * keyTurnSpeed * dt;
            look.y += ((Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f)) * keyTurnSpeed * dt;
#endif

            // Turn the body left/right, tilt only the head up/down.
            transform.Rotate(0f, look.x, 0f, Space.World);
            pitch = Mathf.Clamp(pitch - look.y, -maxPitch, maxPitch);
            if (cameraTransform) cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            Vector3 step = transform.right * move.x + transform.forward * move.y;
            if (step.sqrMagnitude > 1f) step.Normalize();
            transform.position += step * moveSpeed * dt;
        }
    }
}
