using UnityEngine;

namespace PrettyBattle.Nyx
{
    /// <summary>
    /// Animation Event receiver placed on Nyx's animated model object (Nyx_Visual).
    /// Forwards the Frame-8 ApplyMeleeHit() event cleanly to NyxMeleeCombat on the player root.
    /// </summary>
    public class NyxAttackEvent : MonoBehaviour
    {
        private NyxMeleeCombat meleeCombat;

        private void Awake()
        {
            meleeCombat = GetComponentInParent<NyxMeleeCombat>();
        }

        public void ApplyMeleeHit()
        {
            if (meleeCombat == null)
                meleeCombat = GetComponentInParent<NyxMeleeCombat>();

            if (meleeCombat != null)
            {
                meleeCombat.ApplyMeleeHit();
            }
        }
    }
}
