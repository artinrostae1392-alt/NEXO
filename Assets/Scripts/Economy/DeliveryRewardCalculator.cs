using UnityEngine;

namespace Nexo.Economy
{
    /// <summary>
    /// Pure reward calculation for the first delivery-job prototype.
    /// Tune values in the Inspector; the server must validate rewards online.
    /// </summary>
    public sealed class DeliveryRewardCalculator : MonoBehaviour
    {
        [SerializeField, Min(0)] private int baseReward = 120;
        [SerializeField, Min(0)] private int rewardPerKilometer = 45;
        [SerializeField, Min(0)] private int maximumReward = 900;

        public int CalculateReward(Vector3 pickup, Vector3 dropoff)
        {
            float distanceKm = Vector3.Distance(pickup, dropoff) / 1000f;
            int distanceBonus = Mathf.FloorToInt(distanceKm * rewardPerKilometer);
            return Mathf.Clamp(baseReward + distanceBonus, baseReward, maximumReward);
        }
    }
}
