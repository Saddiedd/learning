using SQLite;

namespace Meetings.Models
{
    [Table("Users")]
    public class User
    {
        [PrimaryKey, AutoIncrement]
        public int ID { get; set; }

        [Unique]
        public string Phone { get; set; }

        [Unique]
        public string Email { get; set; }

        [NotNull]
        public string Password { get; set; }

        [NotNull]
        public string Name { get; set; }

        [NotNull]
        public int Age { get; set; }

        [NotNull]
        public string Gender { get; set; } // "Male", "Female"

        // Роль: "User", "Moderator", "Admin"
        [NotNull]
        public string Role { get; set; } = "User";

        // Статус профиля
        public bool IsBlocked { get; set; } = false;
        public int Warnings { get; set; } = 0;

        public string PhotoPath { get; set; } = "";

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? BlockedUntil { get; set; } // Дата разблокировки
        public User() { }

        public User(string name, int age, string email, string phone, string password, string gender)
        {
            Name = name;
            Age = age;
            Email = email;
            Phone = phone;
            Password = password;
            Gender = gender;
        }
    }
}