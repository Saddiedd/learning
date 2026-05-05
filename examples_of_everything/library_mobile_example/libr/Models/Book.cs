using SQLite;

namespace libr.Models
{
    public class Book
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [MaxLength(100)]
        public string Title { get; set; }

        [MaxLength(100)]
        public string Author { get; set; }

        public int Year { get; set; }

        [MaxLength(20)]
        public string Genre { get; set; }

        public bool IsRead { get; set; }
    }
}