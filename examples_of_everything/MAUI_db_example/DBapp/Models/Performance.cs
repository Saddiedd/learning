using SQLite;

namespace DBapp.Models
{
    [Table("performances")]
    public class Performance
    {
        [PrimaryKey, AutoIncrement]
        public int ID { get; set; }

        [NotNull]
        public string Title { get; set; }           // Название спектакля

        public string Description { get; set; }     // Описание
        public string Genre { get; set; }           // Жанр
        public int Duration { get; set; }           // Длительность в минутах
        public string ImageUrl { get; set; }        // Постер

        [NotNull]
        public DateTime PerformanceDate { get; set; } // Дата и время представления

        public decimal Price { get; set; }          // Базовая цена
        public int TotalSeats { get; set; }         // Всего мест в зале
        public bool IsActive { get; set; } = true;  // Активно ли представление
    }
}