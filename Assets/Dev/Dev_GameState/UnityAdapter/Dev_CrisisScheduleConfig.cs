using System;
using System.Globalization;
using UnityEngine;

namespace FloodGame.Dev.GameState
{
    [CreateAssetMenu(menuName = "Flood Game/Dev/Crisis Schedule")]
    public sealed class Dev_CrisisScheduleConfig : ScriptableObject
    {
        [SerializeField, Tooltip("Crisis start time in 24-hour HH:mm format.")]
        private string startClockTime;
        [SerializeField] private double durationHours = 24;
        [SerializeField] private double realSecondsPerGameHour;
        [SerializeField] private double waterSimulationSecondsPerGameHour = 1;

        public Dev_CrisisSchedule CreateSchedule()
        {
            TimeSpan? start = TimeSpan.TryParseExact(startClockTime, @"hh\:mm", CultureInfo.InvariantCulture,
                out TimeSpan parsed) ? parsed : (TimeSpan?)null;
            return new Dev_CrisisSchedule(start, durationHours, realSecondsPerGameHour, waterSimulationSecondsPerGameHour);
        }
    }
}
