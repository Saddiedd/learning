using libr.Data;
using libr.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace libr.ViewModels
{
    public class BooksViewModel : INotifyPropertyChanged
    {
        private readonly BookRepository _repository;
        private Book _selectedBook;
        private string _searchText;

        public ObservableCollection<Book> Books { get; set; }
        public ObservableCollection<Book> FilteredBooks { get; set; }

        public Book SelectedBook
        {
            get => _selectedBook;
            set
            {
                _selectedBook = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsBookSelected));
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                FilterBooks();
            }
        }

        public bool IsBookSelected => SelectedBook != null;

        // Команды
        public ICommand AddBookCommand { get; }
        public ICommand UpdateBookCommand { get; }
        public ICommand DeleteBookCommand { get; }
        public ICommand ClearSelectionCommand { get; }
        public ICommand ToggleReadStatusCommand { get; }

        public BooksViewModel()
        {
            _repository = new BookRepository();
            Books = new ObservableCollection<Book>();
            FilteredBooks = new ObservableCollection<Book>();

            LoadBooks();

            // Инициализация команд
            AddBookCommand = new Command(AddNewBook);
            UpdateBookCommand = new Command(UpdateSelectedBook);
            DeleteBookCommand = new Command(DeleteSelectedBook);
            ClearSelectionCommand = new Command(ClearSelection);
            ToggleReadStatusCommand = new Command(ToggleReadStatus);
        }

        private async void LoadBooks()
        {
            var books = await _repository.GetAllBooksAsync();
            Books.Clear();
            FilteredBooks.Clear();

            foreach (var book in books)
            {
                Books.Add(book);
                FilteredBooks.Add(book);
            }
        }

        private void FilterBooks()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                FilteredBooks.Clear();
                foreach (var book in Books)
                {
                    FilteredBooks.Add(book);
                }
            }
            else
            {
                var filtered = Books.Where(b =>
                    b.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                    b.Author.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                    b.Genre.Contains(SearchText, StringComparison.OrdinalIgnoreCase));

                FilteredBooks.Clear();
                foreach (var book in filtered)
                {
                    FilteredBooks.Add(book);
                }
            }
        }

        private async void AddNewBook()
        {
            var newBook = new Book
            {
                Title = "Новая книга",
                Author = "Неизвестный автор",
                Year = DateTime.Now.Year,
                Genre = "Не указан",
                IsRead = false
            };

            await _repository.AddBookAsync(newBook);
            Books.Add(newBook);
            FilterBooks();

            SelectedBook = newBook;
        }

        private async void UpdateSelectedBook()
        {
            if (SelectedBook != null)
            {
                await _repository.UpdateBookAsync(SelectedBook);
                LoadBooks();
            }
        }

        private async void DeleteSelectedBook()
        {
            if (SelectedBook != null)
            {
                await _repository.DeleteBookAsync(SelectedBook);
                Books.Remove(SelectedBook);
                FilterBooks();
                SelectedBook = null;
            }
        }

        private void ClearSelection()
        {
            SelectedBook = null;
        }

        private async void ToggleReadStatus()
        {
            if (SelectedBook != null)
            {
                SelectedBook.IsRead = !SelectedBook.IsRead;
                await _repository.UpdateBookAsync(SelectedBook);
                OnPropertyChanged(nameof(SelectedBook));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}