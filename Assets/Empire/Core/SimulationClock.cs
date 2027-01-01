using System;

namespace Empire.Core
{
    public enum SimulationSpeed
    {
        Paused = 0,
        Normal = 1,
        Fast2 = 2,
        Fast3 = 3,
        Fast5 = 5,
        Fast10 = 10
    }

    /// <summary>
    /// Relogio economico independente do FPS.
    /// Calendario de jogo: 12 meses x 30 dias (simplificado para economia).
    /// CurrentDate e um DateTime valido (dia clampado ao mes real para compatibilidade).
    /// </summary>
    [Serializable]
    public sealed class SimulationClock
    {
        public const int HoursPerDay = 24;
        public const int DaysPerWeek = 7;
        public const int DaysPerMonth = 30;
        public const int MonthsPerYear = 12;

        public DateTime CurrentDate { get; private set; }
        public int HourOfDay { get; private set; }
        public int DayOfMonth { get; private set; }
        public int Month { get; private set; }
        public int Year { get; private set; }
        public int TotalDaysElapsed { get; private set; }
        public SimulationSpeed Speed { get; private set; } = SimulationSpeed.Paused;

        /// <summary>Segundos reais por hora simulada em velocidade normal.</summary>
        public float RealSecondsPerGameHour { get; set; } = 2.0f;

        private float _accumulator;

        public event Action<int> HourTick;      // hourOfDay
        public event Action<int> DayTick;       // totalDaysElapsed
        public event Action<int> WeekTick;      // week index
        public event Action<int, int> MonthTick; // month, year
        public event Action<int> YearTick;      // year

        public SimulationClock(int startYear = 2026, int startMonth = 1, int startDay = 1, int startHour = 8)
        {
            Year = startYear;
            Month = Math.Clamp(startMonth, 1, 12);
            DayOfMonth = Math.Clamp(startDay, 1, DaysPerMonth);
            HourOfDay = Math.Clamp(startHour, 0, HoursPerDay - 1);
            SyncCurrentDate();
            TotalDaysElapsed = 0;
        }

        public bool IsPaused => Speed == SimulationSpeed.Paused;

        public void SetSpeed(SimulationSpeed speed) => Speed = speed;
        public void SetPaused(bool paused)
        {
            if (paused) Speed = SimulationSpeed.Paused;
            else if (Speed == SimulationSpeed.Paused) Speed = SimulationSpeed.Normal;
        }
        public void Pause() => Speed = SimulationSpeed.Paused;
        public void Resume() => Speed = SimulationSpeed.Normal;

        public void SetDate(DateTime date)
        {
            RestoreDate(date, 0, 0);
        }

        // Legacy saves only have the Gregorian date. New saves retain the 30-day calendar.
        internal void RestoreDate(DateTime date, int simulationDay, int elapsedDays)
        {
            bool hasCalendar = simulationDay >= 1 && simulationDay <= DaysPerMonth;
            Year = date.Year;
            Month = date.Month;
            DayOfMonth = hasCalendar ? simulationDay : Math.Clamp(date.Day, 1, DaysPerMonth);
            HourOfDay = Math.Clamp(date.Hour, 0, HoursPerDay - 1);
            SyncCurrentDate();
            _accumulator = 0f;
            TotalDaysElapsed = hasCalendar ? Math.Max(0, elapsedDays) :
                Math.Max(0, ((Year - 2026) * MonthsPerYear * DaysPerMonth) + ((Month - 1) * DaysPerMonth) + (DayOfMonth - 1));
        }

        public void TogglePause()
        {
            Speed = Speed == SimulationSpeed.Paused ? SimulationSpeed.Normal : SimulationSpeed.Paused;
        }

        /// <summary>Deve ser chamado pelo MonoBehaviour de bootstrap a cada frame.</summary>
        public void Update(float unscaledDeltaTime)
        {
            if (Speed == SimulationSpeed.Paused)
            {
                return;
            }

            float speedMultiplier = (int)Speed;
            _accumulator += unscaledDeltaTime * speedMultiplier;

            while (_accumulator >= RealSecondsPerGameHour)
            {
                _accumulator -= RealSecondsPerGameHour;
                AdvanceHour();
            }
        }

        public void AdvanceHours(int hours)
        {
            for (int i = 0; i < Math.Max(0, hours); i++)
            {
                AdvanceHour();
            }
        }

        public void AdvanceDays(int days) => AdvanceHours(days * HoursPerDay);
        public void AdvanceWeeks(int weeks) => AdvanceDays(weeks * DaysPerWeek);

        private void AdvanceHour()
        {
            HourOfDay++;
            if (HourOfDay >= HoursPerDay)
            {
                HourOfDay = 0;
                AdvanceDay();
            }

            SyncCurrentDate();
            HourTick?.Invoke(HourOfDay);
        }

        private void AdvanceDay()
        {
            TotalDaysElapsed++;
            DayOfMonth++;

            if (DayOfMonth > DaysPerMonth)
            {
                DayOfMonth = 1;
                AdvanceMonth();
            }

            SyncCurrentDate();
            DayTick?.Invoke(TotalDaysElapsed);

            if (TotalDaysElapsed % DaysPerWeek == 0)
            {
                WeekTick?.Invoke(TotalDaysElapsed / DaysPerWeek);
            }
        }

        private void AdvanceMonth()
        {
            Month++;
            if (Month > MonthsPerYear)
            {
                Month = 1;
                Year++;
                SyncCurrentDate();
                YearTick?.Invoke(Year);
            }

            SyncCurrentDate();
            MonthTick?.Invoke(Month, Year);
        }

        private void SyncCurrentDate()
        {
            int maxDay = DateTime.DaysInMonth(Year, Month);
            int safeDay = Math.Clamp(DayOfMonth, 1, maxDay);
            int safeHour = Math.Clamp(HourOfDay, 0, 23);
            CurrentDate = new DateTime(Year, Month, safeDay, safeHour, 0, 0);
        }

        public string GetFormattedDate()
        {
            return $"{DayOfMonth:00}/{Month:00}/{Year} {HourOfDay:00}:00";
        }

        public string GetShortDate()
        {
            return $"{DayOfMonth:00}/{Month:00}/{Year}";
        }
    }
}
