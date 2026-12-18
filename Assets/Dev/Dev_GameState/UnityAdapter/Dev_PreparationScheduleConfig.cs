using System;
using System.Globalization;
using UnityEngine;

namespace FloodGame.Dev.GameState
{
    [CreateAssetMenu(menuName = "Flood Game/Dev/Preparation Schedule")]
    public sealed class Dev_PreparationScheduleConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Preparation start date in yyyy-MM-dd format.")]
        private string startDate;
        [SerializeField, Tooltip("Preparation end date in yyyy-MM-dd format.")]
        private string endDate;
        [SerializeField, Min(1)] private int totalTurns = 1;

        public Dev_PreparationSchedule CreateSchedule()
        {
            return new Dev_PreparationSchedule(ParseDate(startDate), ParseDate(endDate), totalTurns);
        }

        private static DateTime? ParseDate(string value)
        {
            return DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime date) ? date : (DateTime?)null;
        }
    }
}
