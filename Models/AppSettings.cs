namespace ProgramarApagado.Models
{
    public class AppSettings
    {
        public int SelectedHours { get; set; }

        public int SelectedMinutes { get; set; } = 5;

        public int SelectedSeconds { get; set; }

        public int TargetHour { get; set; } = 23;

        public int TargetMinute { get; set; } = 30;

        public string ScheduleMode { get; set; } = "Countdown";

        public string PowerAction { get; set; } = "Shutdown";

        public bool ForceClose { get; set; }

        /// <summary>
        /// "Auto", "Light", or "Dark"
        /// </summary>
        public string Theme { get; set; } = "Auto";
    }
}
