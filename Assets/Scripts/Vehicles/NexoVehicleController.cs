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
        private float fuelCapacity = 60f;
        private float fuel = 60f;
        private float fuelUsePerSecond = .075f;
        public bool IsOccupied { get; private set; }
        public float Fuel => fuel;
        public float FuelCapacity => fuelCapacity;
        public bool HasFuel => fuel > .01f;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = 1100f;
            body.drag = 1.8f;
            body.angularDrag = 4f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            body.centerOfMass = new Vector3(0f, -.35f, 0f);
        }

        public void ConfigureFuel(float capacity, float initialFuel, float usePerSecond)
        {
            fuelCapacity = Mathf.Max(1f, capacity);
            fuel = Mathf.Clamp(initialFuel, 0f, fuelCapacity);
            fuelUsePerSecond = Mathf.Max(.001f, usePerSecond);
        }

        public void SetFuel(float value) { fuel = Mathf.Clamp(value, 0f, fuelCapacity); }
        public float AddFuel(float amount)
        {
            float added = Mathf.Clamp(amount, 0f, fuelCapacity - fuel);
            fuel += added;
            return added;
        }

        public void SetOccupied(bool occupied) { IsOccupied = occupied; input = Vector2.zero; }
        public void SetDriveInput(Vector2 value) => input = Vector2.ClampMagnitude(value, 1f);

        private void FixedUpdate()
        {
            if (!IsOccupied || !HasFuel) { if (!HasFuel) input = Vector2.zero; return; }
            fuel = Mathf.Max(0f, fuel - Mathf.Abs(input.y) * fuelUsePerSecond * Time.fixedDeltaTime);
            if (!HasFuel) { input = Vector2.zero; return; }
            float speed = input.y >= 0f ? forwardSpeed : reverseSpeed;
            body.MovePosition(body.position + transform.forward * (input.y * speed * Time.fixedDeltaTime));
            if (Mathf.Abs(input.y) > .05f)
            {
                float direction = input.y >= 0f ? 1f : -1f;
                Quaternion turn = Quaternion.Euler(0f, input.x * steeringSpeed * direction * Time.fixedDeltaTime, 0f);
                body.MoveRotation(body.rotation * turn);
            }
        }
    }
}