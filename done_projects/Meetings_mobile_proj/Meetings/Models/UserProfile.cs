using SQLite;

namespace Meetings.Models
{
    [Table("UserProfiles")]
    public class UserProfile
    {
        [PrimaryKey, AutoIncrement]
        public int ID { get; set; }

        [NotNull]
        public int UserID { get; set; } // FK к Users

        public string PhotoPath { get; set; } // Путь к фото
        public string Bio { get; set; } = ""; // "Обо мне"

        // Интересы (строка с separator, например: "sports,drawing,music")
        public string Interests { get; set; } = "";

        // Дата создания профиля
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Дата последнего обновления
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        // Статус заявки на изменение профиля
        public string ProfileChangeStatus { get; set; } = "Approved"; // "Pending", "Approved", "Rejected"
    }
}
