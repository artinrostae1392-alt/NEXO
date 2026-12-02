using UnityEngine;

namespace Nexo.Vehicles
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class NexoVehicleController : MonoBehaviour
    {
        [SerializeField] private float forwardSpeed = 11f;
        [SerializeField] private float reverseSpeed = 5f;
        [SerializeField] private float steeringSpeed = 85f;
        private Rigidbody body;
        private Vector2 input;
        public bool IsOccupied { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = 950f;
            body.drag = 1.8f;
            body.angularDrag = 4f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            body.centerOfMass = new Vector3(0f, -0.35f, 0f);
        }

        public void SetOccupied(bool occupied) { IsOccupied = occupied; input = Vector2.zero; }
        public void SetDriveInput(Vector2 value) => input = Vector2.ClampMagnitude(value, 1f);

        private void FixedUpdate()
        {
            if (!IsOccupied) return;
            float speed = input.y >= 0f ? forwardSpeed : reverseSpeed;
            body.MovePosition(body.position + transform.forward * (input.y * speed * Time.fixedDeltaTime));
            if (Mathf.Abs(input.y) > 0.05f)
            {
                float direction = input.y >= 0f ? 1f : -1f;
                Quaternion turn = Quaternion.Euler(0f, input.x * steeringSpeed * direction * Time.fixedDeltaTime, 0f);
                body.MoveRotation(body.rotation * turn);
            }
        }
    }
}