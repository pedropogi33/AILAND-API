namespace AILAND.API.Models
{
    public class Notifications
    {
        public int Id { get; set; }
        public string DeviceId { get; set; }
        public string Title { get; set; }
        public string Message { get; set; }
        public string Icon { get; set; } = "fa-bell";
        public string LevelClass { get; set; } = "text-warning";
        public bool IsRead { get; set; } = false;
        public DateTime ReadingDate { get; set; } = DateTime.UtcNow;
    }
}
