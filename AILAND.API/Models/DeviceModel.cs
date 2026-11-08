using System;

namespace AILAND.API.Models
{
    public class DeviceModel
    {
        public int Id { get; set; }
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public int UserId { get; set; }
        public DateTime? LastSeen { get; set; }
    }
}