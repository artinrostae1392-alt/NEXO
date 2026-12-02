using UnityEngine;

namespace Nexo.CameraSystem
{
    /// <summary>
    /// Orbit camera for touch and mouse input. Call AddLookDelta from the input layer.
    /// </summary>
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.55f, 0f);
        [SerializeField, Min(0.1f)] private float distance = 4.5f;
        [SerializeField] private float sensitivity = 0.18f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField, Min(0f)] private float followSharpness = 14f;

        private float yaw;
        private float pitch = 12f;

        public void SetTarget(Transform value) => target = value;

        public void AddLookDelta(Vector2 delta)
        {
            yaw += delta.x * sensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * sensitivity, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 focus = target.position + targetOffset;
            Vector3 desired = focus - rotation * Vector3.forward * distance;
            float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, blend);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, blend);
        }
    }
}
