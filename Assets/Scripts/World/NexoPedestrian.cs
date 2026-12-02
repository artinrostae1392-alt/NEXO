using UnityEngine;

namespace Nexo.World
{
    public sealed class NexoPedestrian : MonoBehaviour
    {
        [SerializeField] private float walkSpeed = 1.15f;
        private Vector3[] route;
        private int targetIndex;

        public void SetRoute(Vector3[] points, float speed)
        {
            route = points;
            walkSpeed = speed;
            targetIndex = 0;
        }

        private void Update()
        {
            if (route == null || route.Length == 0) return;
            Vector3 target = route[targetIndex];
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            if (delta.magnitude < 0.65f)
            {
                targetIndex = (targetIndex + 1) % route.Length;
                return;
            }
            Vector3 direction = delta.normalized;
            transform.position += direction * walkSpeed * Time.deltaTime;
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(direction), 7f * Time.deltaTime);
        }
    }
}