using UnityEngine;

namespace Nexo.Player
{
    /// <summary>
    /// Small bridge between on-screen controls and the player motor.
    /// A joystick UI can call SetMove; a camera drag area can call SetLook.
    /// </summary>
    public sealed class MobileMoveInput : MonoBehaviour
    {
        [SerializeField] private ThirdPersonMotor motor;
        [SerializeField] private Nexo.CameraSystem.ThirdPersonCameraRig cameraRig;

        public void SetMove(Vector2 value)
        {
            if (motor != null) motor.SetMoveInput(value);
        }

        public void SetLook(Vector2 delta)
        {
            if (cameraRig != null) cameraRig.AddLookDelta(delta);
        }

        public void ClearMove()
        {
            if (motor != null) motor.SetMoveInput(Vector2.zero);
        }
    }
}
