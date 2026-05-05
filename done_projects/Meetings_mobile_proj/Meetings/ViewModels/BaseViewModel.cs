// ============================================
// 📁 ViewModels/BaseViewModel.cs (ФИНАЛЬНАЯ)
// ============================================
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace Meetings.ViewModels
{
    public class BaseViewModel : INotifyPropertyChanged
    {
        bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return false;

            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            return true;
        }

        protected ICommand CreateCommand(Action execute) => new Command(execute);
        protected ICommand CreateAsyncCommand(Func<Task> execute) => new Command(async () => await execute());

        protected ICommand CreateCommand<T>(Action<T> execute) => new Command<T>(execute);

        protected ICommand CreateAsyncCommand<T>(Func<T, Task> execute)
            => new Command<T>(async (param) => await execute(param));
    }
}
