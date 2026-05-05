namespace MarineWeatherApp;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
        DaysPicker.SelectedIndex = 1; // 2 дня по умолчанию
    }

    private async void OnMarineClicked(object sender, EventArgs e)
    {
        await GetMarineWeather();
    }

    private void OnClearClicked(object sender, EventArgs e)
    {
        ClearResults();
    }

    private async Task GetMarineWeather()
    {
        try
        {
            // Показать индикатор загрузки
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            MarineButton.IsEnabled = false;
            ErrorLabel.IsVisible = false;

            // Здесь будет вызов вашего сервиса
            // var marineData = await weather.QueryMarineWeatherXML();

            // Временно показываем тестовые данные
            await Task.Delay(1000); // Имитация загрузки
            ShowTestData();
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка: {ex.Message}");
        }
        finally
        {
            // Скрыть индикатор загрузки
            LoadingIndicator.IsVisible = false;
            LoadingIndicator.IsRunning = false;
            MarineButton.IsEnabled = true;
        }
    }

    private void ShowTestData()
    {
        // Очистить предыдущие данные
        ForecastContainer.Children.Clear();
        HourlyContainer.Children.Clear();

        // Установить заголовок
        ResultsHeader.Text = "Морская погода - Тестовые данные";
        LocationInfo.Text = "Volgograd, Volgograd, Russia";
        CoordinatesInfo.Text = "Широта: 48.8047, Долгота: 44.5858";

        // Тестовые данные для дня
        var dayFrame = new Frame
        {
            BackgroundColor = Color.FromArgb("#F8F9FA"),
            BorderColor = Color.FromArgb("#DEE2E6"),
            CornerRadius = 8,
            Padding = 12,
            Margin = new Thickness(0, 5)
        };

        var layout = new VerticalStackLayout { Spacing = 8 };

        // Дата
        layout.Children.Add(new Label
        {
            Text = "2025-11-10",
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#2C3E50")
        });

        // Основные параметры
        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(),
                new ColumnDefinition()
            },
            RowDefinitions =
            {
                new RowDefinition(),
                new RowDefinition(),
                new RowDefinition(),
                new RowDefinition()
            },
            ColumnSpacing = 10,
            RowSpacing = 5
        };

        AddGridLabel(grid, 0, 0, "Температура воды:", "23°C");
        AddGridLabel(grid, 1, 0, "Состояние:", "Облачно");
        AddGridLabel(grid, 2, 0, "Ветер:", "9.4 км/ч");
        AddGridLabel(grid, 3, 0, "Волны:", "0.2 м");

        layout.Children.Add(grid);

        // Приливы
        var tidesFrame = new Frame
        {
            BackgroundColor = Color.FromArgb("#EAECEE"),
            CornerRadius = 6,
            Padding = 8
        };

        var tidesLayout = new VerticalStackLayout { Spacing = 4 };
        tidesLayout.Children.Add(new Label
        {
            Text = "Приливы:",
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#2C3E50")
        });

        tidesLayout.Children.Add(new Label
        {
            Text = "07:19 - LOW: 0.41 м",
            FontSize = 11,
            TextColor = Color.FromArgb("#566573")
        });

        tidesLayout.Children.Add(new Label
        {
            Text = "13:21 - HIGH: 0.56 м",
            FontSize = 11,
            TextColor = Color.FromArgb("#566573")
        });

        tidesFrame.Content = tidesLayout;
        layout.Children.Add(tidesFrame);

        // Астрономия
        var astroGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(),
                new ColumnDefinition()
            },
            RowDefinitions =
            {
                new RowDefinition(),
                new RowDefinition()
            },
            ColumnSpacing = 10,
            RowSpacing = 3
        };

        AddGridLabel(astroGrid, 0, 0, "Восход:", "07:11 AM");
        AddGridLabel(astroGrid, 1, 0, "Закат:", "05:33 PM");

        layout.Children.Add(astroGrid);
        dayFrame.Content = layout;

        ForecastContainer.Children.Add(dayFrame);

        // Тестовые почасовые данные
        for (int i = 0; i < 5; i++)
        {
            var hourFrame = new Frame
            {
                BackgroundColor = Colors.White,
                BorderColor = Color.FromArgb("#D6DBDF"),
                CornerRadius = 6,
                Padding = 8,
                Margin = new Thickness(2)
            };

            var hourGrid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(),
                    new ColumnDefinition(),
                    new ColumnDefinition(),
                    new ColumnDefinition()
                },
                ColumnSpacing = 5
            };

            hourGrid.Add(new Label
            {
                Text = $"{i + 8}:00",
                FontSize = 10,
                TextColor = Color.FromArgb("#2C3E50")
            }, 0, 0);

            hourGrid.Add(new Label
            {
                Text = $"{22 + i}°C",
                FontSize = 10,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#E74C3C")
            }, 1, 0);

            hourGrid.Add(new Label
            {
                Text = $"{7 + i} км/ч",
                FontSize = 10,
                TextColor = Color.FromArgb("#3498DB")
            }, 2, 0);

            hourGrid.Add(new Label
            {
                Text = $"0.{i} м",
                FontSize = 10,
                TextColor = Color.FromArgb("#2980B9")
            }, 3, 0);

            hourFrame.Content = hourGrid;
            HourlyContainer.Children.Add(hourFrame);
        }

        // Показать результаты
        ResultsFrame.IsVisible = true;
    }

    private void AddGridLabel(Grid grid, int row, int col, string labelText, string valueText)
    {
        grid.Add(new Label
        {
            Text = labelText,
            FontSize = 12,
            TextColor = Color.FromArgb("#566573")
        }, col, row);

        grid.Add(new Label
        {
            Text = valueText,
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#2C3E50")
        }, col + 1, row);
    }

    private void ClearResults()
    {
        ResultsFrame.IsVisible = false;
        ErrorLabel.IsVisible = false;
        ForecastContainer.Children.Clear();
        HourlyContainer.Children.Clear();
        CityEntry.Text = "Volgograd";
        DaysPicker.SelectedIndex = 1;
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
        ResultsFrame.IsVisible = false;
    }
}