using System.Windows;
using System.Windows.Shapes;
using System.Windows.Threading;
using WpfApp4_datagrid_big_data.Models;
using WpfApp4_datagrid_big_data.ViewModels;

namespace WpfApp4_datagrid_big_data;
public partial class MainWindow : Window
{
    private readonly TradeDataViewModel _viewModel;
    private readonly Random _random = new Random();
    private readonly DispatcherTimer _simulateTimer;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new TradeDataViewModel();
        DataContext = _viewModel;

        // 模拟实时数据推送（每秒1000笔）
        _simulateTimer = new DispatcherTimer();
        _simulateTimer.Interval = TimeSpan.FromMilliseconds(1);
        _simulateTimer.Tick += SimulateDataPush;
        _simulateTimer.Start();
    }

    private void SimulateDataPush(object sender, EventArgs e)
    {
        var trade = new TradeData
        {
            Time = DateTime.Now,
            Code = $"SH60{_random.Next(0, 1000):D4}",
            Price = (decimal)(_random.NextDouble() * 100 + 10),
            Volume = _random.Next(100, 10000) * 100,
            Direction = _random.Next(2) == 0 ? "买" : "卖"
        };

        _viewModel.OnTradeReceived(trade);
    }

    private void GoToPage_Click(object sender, RoutedEventArgs e)
    {
        if (int.TryParse(txtPageNumber.Text, out int pageNumber))
        {
            _viewModel.CurrentPage = pageNumber;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _simulateTimer?.Stop();
        base.OnClosed(e);
    }
}