using System.Windows;
using MovieNight.Desktop.Services;

namespace MovieNight.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly ApiClient api = new("http://localhost:8081");

    public MainWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        StatusText.Text = "Загрузка каталога…";
        var items = await api.GetItemsAsync();

        if (items is null)
        {
            StatusText.Text = "API недоступен (запустите MovieNight.Api на http://localhost:8081)";
            return;
        }

        CardsList.ItemsSource = items;
        StatusText.Text = $"В каталоге: {items.Count}";
    }
}
