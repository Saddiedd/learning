namespace Meetings.Services
{
    public interface ITabVisibilityService
    {
        bool AreTabsVisible { get; set; }
        event EventHandler<bool> TabsVisibilityChanged;
    }

    public class TabVisibilityService : ITabVisibilityService
    {
        private bool _areTabsVisible = false;

        public bool AreTabsVisible
        {
            get => _areTabsVisible;
            set
            {
                if (_areTabsVisible != value)
                {
                    _areTabsVisible = value;
                    TabsVisibilityChanged?.Invoke(this, value);
                }
            }
        }

        public event EventHandler<bool> TabsVisibilityChanged;
    }
}
