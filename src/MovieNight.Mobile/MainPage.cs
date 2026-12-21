using Microsoft.Maui.Controls;

namespace MovieNight.Mobile;

/// <summary>Стартовая страница: каркас с тёмной темой. Дальше подключаем API.</summary>
public class MainPage : ContentPage
{
    private readonly Label status = new()
    {
        Text = "MovieNight · Android",
        FontSize = 24,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.White,
        HorizontalTextAlignment = TextAlignment.Center
    };

    public MainPage()
    {
        Content = new VerticalStackLayout
        {
            Padding = 24,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                new Label
                {
                    Text = "◉",
                    FontSize = 48,
                    TextColor = Color.FromArgb("#7c5cff"),
                    HorizontalTextAlignment = TextAlignment.Center
                },
                status,
                new Label
                {
                    Text = "Каркас приложения готов. Подключение API — следующий шаг.",
                    TextColor = Colors.Gray,
                    HorizontalTextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 12, 0, 0)
                }
            }
        };
        BackgroundColor = Color.FromArgb("#0d1117");
    }
}
