using SQLite;

namespace DBapp.Models
{
    [Table("seats")]
    public class Seat
    {
        [PrimaryKey, AutoIncrement]
        public int ID { get; set; }

        [NotNull]
        public int PerformanceID { get; set; }

        [NotNull]
        public int Row { get; set; }

        [NotNull]
        public int Number { get; set; }

        [NotNull]
        public string Sector { get; set; } = "Партер";

        public decimal PriceMultiplier { get; set; } = 1.0m;
        public bool IsAvailable { get; set; } = true;

        [Ignore]
        public string SeatInfo => $"Ряд {Row}, Место {Number} ({Sector})";

        [Ignore]
        public decimal CalculatedPrice { get; set; }

        // Метод для расчета цены на основе базовой цены представления
        public void CalculatePrice(decimal basePrice)
        {
            CalculatedPrice = basePrice * PriceMultiplier;
        }
    }
}