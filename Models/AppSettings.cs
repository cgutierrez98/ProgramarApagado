namespace ProgramarApagado.Models
{
    public class AppSettings
    {
        public int SelectedHours { get; set; }

        public int SelectedMinutes { get; set; } = 5;

        public int SelectedSeconds { get; set; }

        public string Theme { get; set; } = "Light";
    }
}