namespace DBapp.Models
{
    public static class UserRole
    {
        public const string Admin = "Admin";
        public const string Manager = "Manager";
        public const string User = "User";

        public static string[] GetAllRoles() => new[] { Admin, Manager, User };

        public static string GetDisplayName(string role)
        {
            return role switch
            {
                Admin => "Администратор",
                Manager => "Менеджер",
                User => "Пользователь",
                _ => role
            };
        }
    }
}