using Meetings.ViewModels;

namespace Meetings.Views
{
    public partial class AdminPanelPage : ContentPage
    {
        public AdminPanelPage(AdminPanelViewModel vm)
        {
            InitializeComponent();
            BindingContext = vm;
        }
    }
}
