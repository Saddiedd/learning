
using libr.Models;
using SQLite;
using System.Collections.ObjectModel;

namespace libr.Data
{
    public class BookRepository
    {
        private SQLiteAsyncConnection _database;

        public BookRepository()
        {
            InitializeDatabase();
        }

        private async void InitializeDatabase()
        {
            if (_database != null)
                return;

            // Создаем соединение с базой данных
            var databasePath = Path.Combine(FileSystem.AppDataDirectory, "books.db");
            _database = new SQLiteAsyncConnection(databasePath);

            // Создаем таблицу книг
            await _database.CreateTableAsync<Book>();

            // Добавляем тестовые данные, если таблица пуста
            var count = await _database.Table<Book>().CountAsync();
            if (count == 0)
            {
                await AddSampleBooks();
            }
        }

        private async Task AddSampleBooks()
        {
            var sampleBooks = new List<Book>
            {
                new Book { Title = "Преступление и наказание", Author = "Федор Достоевский", Year = 1866, Genre = "Роман", IsRead = true },
                new Book { Title = "Мастер и Маргарита", Author = "Михаил Булгаков", Year = 1967, Genre = "Роман", IsRead = false },
                new Book { Title = "1984", Author = "Джордж Оруэлл", Year = 1949, Genre = "Антиутопия", IsRead = true }
            };

            foreach (var book in sampleBooks)
            {
                await _database.InsertAsync(book);
            }
        }

        // CRUD операции

        public Task<List<Book>> GetAllBooksAsync()
        {
            return _database.Table<Book>().ToListAsync();
        }

        public Task<Book> GetBookAsync(int id)
        {
            return _database.Table<Book>().Where(b => b.Id == id).FirstOrDefaultAsync();
        }

        public Task<int> AddBookAsync(Book book)
        {
            return _database.InsertAsync(book);
        }

        public Task<int> UpdateBookAsync(Book book)
        {
            return _database.UpdateAsync(book);
        }

        public Task<int> DeleteBookAsync(Book book)
        {
            return _database.DeleteAsync(book);
        }

        public Task<List<Book>> SearchBooksAsync(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return GetAllBooksAsync();

            return _database.Table<Book>()
                .Where(b => b.Title.Contains(searchTerm) ||
                           b.Author.Contains(searchTerm) ||
                           b.Genre.Contains(searchTerm))
                .ToListAsync();
        }
    }
}