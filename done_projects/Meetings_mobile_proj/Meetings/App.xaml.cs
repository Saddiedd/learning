namespace Meetings
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            MainPage = new AppShell();  // ✅ Просто так
        }
    }
}
