using SQLite;

namespace Meetings.Models
{
    [Table("Complaints")]
    public class Complaint
    {
        [PrimaryKey, AutoIncrement]
        public int ID { get; set; }

        [Indexed]
        public int ComplaintFromUserID { get; set; } // Кто пожаловался

        [Indexed]
        public int ComplaintAboutUserID { get; set; } // На кого пожаловались

        public string Reason { get; set; } = ""; // Причина жалобы
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string Status { get; set; } = "Open"; // Open, Resolved, Rejected
        public string Resolution { get; set; } = ""; // Решение модератора
        public int? ModeratorID { get; set; } // Кто рассмотрел жалобу
        public DateTime? ResolvedAt { get; set; }
    }
}