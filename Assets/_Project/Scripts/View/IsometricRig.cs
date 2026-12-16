using UnityEngine;
using UnityEngine.InputSystem;

namespace Dungeon.View
{
    public sealed class IsometricRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float pitch = 50f;
        [SerializeField] private float yaw = 45f;
        [SerializeField] private float distance = 18f;
        [SerializeField] private float minDistance = 10f;
        [SerializeField] private float maxDistance = 32f;
        [SerializeField] private float yawSpeed = 80f;
        [SerializeField] private float zoomSpeed = 1.5f;

        private void LateUpdate()
        {
            if (target == null)
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.qKey.isPressed)
                    yaw -= yawSpeed * Time.deltaTime;
                if (keyboard.eKey.isPressed)
                    yaw += yawSpeed * Time.deltaTime;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.middleButton.isPressed)
                    yaw += mouse.delta.ReadValue().x * 0.2f;

                var scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f)
                    distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * zoomSpeed, minDistance, maxDistance);
            }

            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(target.position + rotation * new Vector3(0f, 0f, -distance), rotation);
        }
    }
}
