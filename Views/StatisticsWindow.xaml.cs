using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Client.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Client.Views;

public partial class StatisticsWindow : Window
{
    private const string API_URL = "http://localhost:7777/api";
    private readonly User _user;

    public StatisticsWindow(User user)
    {
        InitializeComponent();
        _user = user;
        LoadStatistics();
    }

    private async void LoadStatistics()
    {
        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync($"{API_URL}/Statistics?userId={_user.Id}");
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var settings = new JsonSerializerSettings
                {
                    ContractResolver = new CamelCasePropertyNamesContractResolver()
                };
                var stats = JsonConvert.DeserializeObject<StatisticsResponse>(json, settings);
                if (stats != null)
                {
                    TotalAdsText.Text = $"Всего объявлений: {stats.TotalAds}";
                    TotalCostText.Text = $"Общая стоимость: {stats.TotalCost:F2} BYN";
                    AverageCostText.Text = $"Средняя стоимость: {stats.AverageCost:F2} BYN";
                    CategoryDataGrid.ItemsSource = stats.CategoryStatistics ?? new List<CategoryStatistics>();
                    CostRangeDataGrid.ItemsSource = stats.CostRangeStatistics ?? new List<CostRangeStatistics>();
                    
                    // Draw charts
                    if (stats.CategoryStatistics != null && stats.CategoryStatistics.Any())
                    {
                        DrawPieChart(CountChartCanvas, CountChartLegend, stats.CategoryStatistics, 
                            s => (double)s.AdCount, "шт.");
                        DrawPieChart(CostChartCanvas, CostChartLegend, stats.CategoryStatistics, 
                            s => (double)s.TotalCost, "BYN");
                    }
                }
            }
            else
            {
                MessageBox.Show("Не удалось загрузить статистику. Убедитесь, что у вас есть права администратора.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки статистики: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    private void DrawPieChart(Canvas canvas, ItemsControl legend, List<CategoryStatistics> data, 
        Func<CategoryStatistics, double> valueSelector, string valueType)
    {
        canvas.Children.Clear();
        if (legend != null)
        {
            legend.Items.Clear();
        }

        if (data == null || !data.Any())
            return;

        var total = data.Sum(valueSelector);
        if (total == 0)
            return;

        var centerX = 200.0;
        var centerY = 200.0;
        var radius = 150.0;

        var colors = new[]
        {
            Color.FromRgb(33, 150, 243),   // Blue
            Color.FromRgb(76, 175, 80),     // Green
            Color.FromRgb(255, 152, 0),     // Orange
            Color.FromRgb(156, 39, 176),    // Purple
            Color.FromRgb(244, 67, 54),     // Red
            Color.FromRgb(0, 188, 212),    // Cyan
            Color.FromRgb(255, 235, 59),   // Yellow
            Color.FromRgb(121, 85, 72)      // Brown
        };

        double currentAngle = -90; // Start from top
        var legendItems = new List<StackPanel>();
        int colorIndex = 0;

        foreach (var item in data.OrderByDescending(valueSelector))
        {
            var value = valueSelector(item);
            var percentage = (value / total) * 100;
            var angle = (value / total) * 360;

            if (angle > 0)
            {
                var color = colors[colorIndex % colors.Length];
                var brush = new SolidColorBrush(color);

                // Draw pie slice
                var path = new Path
                {
                    Fill = brush,
                    Stroke = Brushes.White,
                    StrokeThickness = 2
                };

                // Calculate start and end points
                var startAngleRad = currentAngle * Math.PI / 180;
                var endAngle = currentAngle + angle;
                var endAngleRad = endAngle * Math.PI / 180;
                
                var startX = centerX + radius * Math.Cos(startAngleRad);
                var startY = centerY + radius * Math.Sin(startAngleRad);
                var endX = centerX + radius * Math.Cos(endAngleRad);
                var endY = centerY + radius * Math.Sin(endAngleRad);

                // Create path for pie slice
                var pathData = new PathGeometry();
                var figure = new PathFigure
                {
                    StartPoint = new System.Windows.Point(centerX, centerY),
                    IsClosed = true
                };

                // Line from center to start of arc
                figure.Segments.Add(new LineSegment(new System.Windows.Point(startX, startY), false));

                // Arc from start to end
                var arcSegment = new ArcSegment
                {
                    Point = new System.Windows.Point(endX, endY),
                    Size = new System.Windows.Size(radius, radius),
                    SweepDirection = SweepDirection.Clockwise,
                    IsLargeArc = angle > 180
                };
                figure.Segments.Add(arcSegment);

                // Line back to center (IsClosed=true will close it automatically, but we add it for clarity)
                figure.Segments.Add(new LineSegment(new System.Windows.Point(centerX, centerY), false));

                pathData.Figures.Add(figure);
                path.Data = pathData;

                Canvas.SetLeft(path, 0);
                Canvas.SetTop(path, 0);
                canvas.Children.Add(path);

                // Add legend item with color indicator
                var legendPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Margin = new Thickness(0, 5, 0, 5)
                };
                
                var colorBox = new Border
                {
                    Width = 20,
                    Height = 20,
                    Background = brush,
                    BorderBrush = Brushes.Gray,
                    BorderThickness = new Thickness(1),
                    Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                
                var legendText = new TextBlock
                {
                    Text = $"{item.CategoryName}: {percentage:F1}% ({value:F0} {valueType})",
                    FontSize = 13,
                    FontFamily = new FontFamily("Segoe UI"),
                    VerticalAlignment = VerticalAlignment.Center
                };
                
                legendPanel.Children.Add(colorBox);
                legendPanel.Children.Add(legendText);
                legendItems.Add(legendPanel);

                // Add percentage label on slice (only if slice is large enough)
                if (angle > 10)
                {
                    var labelAngle = currentAngle + angle / 2;
                    var labelAngleRad = labelAngle * Math.PI / 180;
                    var labelRadius = radius * 0.7;
                    var labelX = centerX + labelRadius * Math.Cos(labelAngleRad);
                    var labelY = centerY + labelRadius * Math.Sin(labelAngleRad);

                    var label = new TextBlock
                    {
                        Text = $"{percentage:F1}%",
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        FontFamily = new FontFamily("Segoe UI"),
                        Foreground = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Effect = new System.Windows.Media.Effects.DropShadowEffect
                        {
                            Color = Colors.Black,
                            BlurRadius = 3,
                            ShadowDepth = 1
                        }
                    };

                    Canvas.SetLeft(label, labelX - 25);
                    Canvas.SetTop(label, labelY - 10);
                    canvas.Children.Add(label);
                }

                currentAngle += angle;
                colorIndex++;
            }
        }

        if (legend != null)
        {
            foreach (var item in legendItems)
            {
                legend.Items.Add(item);
            }
        }
    }
}

public class StatisticsResponse
{
    public int TotalAds { get; set; }
    public decimal TotalCost { get; set; }
    public decimal AverageCost { get; set; }
    public List<CategoryStatistics>? CategoryStatistics { get; set; }
    public List<CostRangeStatistics>? CostRangeStatistics { get; set; }
}

public class CategoryStatistics
{
    public string CategoryName { get; set; } = string.Empty;
    public int AdCount { get; set; }
    public decimal TotalCost { get; set; }
    public decimal AverageCost { get; set; }
}

public class CostRangeStatistics
{
    public string Range { get; set; } = string.Empty;
    public int AdCount { get; set; }
}
