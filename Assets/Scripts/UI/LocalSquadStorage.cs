using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace HaremSeeker.UI
{
    /// <summary>
    /// Persistent PlayerPrefs storage for the player's 3-hero 10-hex squad formation.
    /// </summary>
    public static class LocalSquadStorage
    {
        public const string PlayerPrefsKey = "HS_LITE_SAVED_SQUAD_V1";

        public static DeploymentSlot[] LoadSavedSlots()
        {
            string raw = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(raw) &&
                SquadFormation.TryDeserialize(raw, out DeploymentSlot[] slots) &&
                SquadFormation.IsValidFormation(slots))
            {
                return slots;
            }

            return SquadFormation.CreatePresetA();
        }

        public static bool SaveSlots(IReadOnlyList<DeploymentSlot> slots)
        {
            if (slots == null || !SquadFormation.IsValidFormation(slots))
                return false;

            DeploymentSlot[] normalized = SquadFormation.NormalizeOrDefault(slots);
            if (!SquadFormation.IsValidFormation(normalized))
                return false;

            string serialized = SquadFormation.Serialize(normalized);
            if (string.IsNullOrEmpty(serialized))
                return false;

            PlayerPrefs.SetString(PlayerPrefsKey, serialized);
            PlayerPrefs.Save();
            return true;
        }

        public static void ClearSavedSlots()
        {
            PlayerPrefs.DeleteKey(PlayerPrefsKey);
            PlayerPrefs.Save();
        }
    }
}
