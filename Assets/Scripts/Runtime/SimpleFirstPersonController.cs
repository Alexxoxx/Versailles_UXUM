using UnityEngine;
using UnityEngine.InputSystem;

namespace VersaillesUXUM
{
    /// <summary>
    /// Minimal Day-1 first-person controller (WASD / ZQSD + Mouse look + Shift sprint, Esc to release cursor).
    /// Uses Unity's Input System (activeInputHandler = 1).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class SimpleFirstPersonController : MonoBehaviour
    {
        public Transform cameraPivot;
        public float walkSpeed = 4.5f;
        public float sprintSpeed = 8.5f;
        public float mouseSensitivity = 0.16f;
        public float gravity = 20f;

        CharacterController cc;
        float yaw, pitch;
        float vy;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;

            if (Cursor.lockState != CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (Cursor.lockState == CursorLockMode.Locked && kb.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            Vector2 move = Vector2.zero;
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, -80f, 80f);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (cameraPivot) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (move.sqrMagnitude > 1f) move.Normalize();
            }

            float speed = kb.leftShiftKey.isPressed ? sprintSpeed : walkSpeed;
            Vector3 horiz = (transform.forward * move.y + transform.right * move.x) * speed;

            if (cc.isGrounded && vy < 0f) vy = -2f;
            else vy -= gravity * Time.deltaTime;

            cc.Move(new Vector3(horiz.x, vy, horiz.z) * Time.deltaTime);
        }
    }
}
