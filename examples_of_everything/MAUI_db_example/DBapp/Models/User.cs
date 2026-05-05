using SQLite;

namespace DBapp.Models
{
    [Table("users")]
    public class User
    {
        [PrimaryKey, AutoIncrement]
        public int ID { get; set; }

        [NotNull, Unique]
        public string Username { get; set; }

        [NotNull]
        public string Password { get; set; } // В реальном приложении нужно хэшировать

        [NotNull]
        public string Role { get; set; } // "Admin", "Manager", "User"

        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;

        [Ignore]
        public bool IsAdmin => Role == "Admin";

        [Ignore]
        public bool IsManager => Role == "Manager" || Role == "Admin";

        [Ignore]
        public bool CanManagePerformances => IsManager;

        [Ignore]
        public bool CanManageUsers => IsAdmin;
    }
}