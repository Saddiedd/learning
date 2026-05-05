using Meetings.ViewModels;

namespace Meetings.Views
{
    public partial class ModeratorPanelPage : ContentPage
    {
        public ModeratorPanelPage(ModeratorPanelViewModel vm)
        {
            InitializeComponent();
            BindingContext = vm;
        }

        protected override void OnNavigatedTo(NavigatedToEventArgs args)
        {
            base.OnNavigatedTo(args);
            var vm = (ModeratorPanelViewModel)BindingContext;
            // При загрузке страницы очищаем поиск
            vm.ClearSearch();
        }
        private void OnSearchEntryCompleted(object sender, EventArgs e)
        {
            var viewModel = BindingContext as ModeratorPanelViewModel;
            if (viewModel != null && !string.IsNullOrWhiteSpace(viewModel.SearchEmail))
            {
                viewModel.SearchUserCommand.Execute(null);
            }
        }
    }
}