using System;

namespace Application.DTOs
{
    public class NotificationDto
    {
        public int NotificationID { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Body { get; set; }
        public string? RelatedEntity { get; set; }
        public int? RelatedID { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}