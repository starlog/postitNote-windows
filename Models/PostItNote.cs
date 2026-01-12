using System;
using System.Text.Json.Serialization;

namespace PostItNotes.Models
{
    public class PostItNote
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; } = 250;
        public double Height { get; set; } = 250;
        public string Color { get; set; } = "#FFFF88"; // 기본 노란색
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime ModifiedAt { get; set; } = DateTime.Now;
    }
}
