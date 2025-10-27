using System.Windows;
using System.Windows.Shapes;
using System.Windows.Threading;
using WpfApp4_datagrid_big_data.Models;

namespace WpfApp4_datagrid_big_data;
public partial class MainWindow : Window
{
    private readonly TradeDataViewModel _viewModel;
    private readonly Random _random = new Random();
    private readonly DispatcherTimer _simulateTimer;
    private const int BATCH_SIZE = 100; // 每次批量插入100条

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new TradeDataViewModel();
        DataContext = _viewModel;

        // 模拟实时数据推送（每100ms插入100条，相当于每秒1000笔）
        _simulateTimer = new DispatcherTimer();
        _simulateTimer.Interval = TimeSpan.FromMilliseconds(1);
        _simulateTimer.Tick += SimulateBatchDataPush;
        _simulateTimer.Start();
    }

    private void SimulateBatchDataPush(object sender, EventArgs e)
    {
        // 批量生成100条数据
        var batch = new List<TradeData>(BATCH_SIZE);
        var now = DateTime.Now;

        for (int i = 0; i < BATCH_SIZE; i++)
        {
            var trade = new TradeData
            {
                Time = now.AddMilliseconds(i), // 每条数据时间递增1毫秒
                Code = $"SH60{_random.Next(0, 1000):D4}",
                Price = (decimal)(_random.NextDouble() * 100 + 10),
                Volume = _random.Next(100, 10000) * 100,
                Direction = _random.Next(2) == 0 ? "买" : "卖"
            };

            batch.Add(trade);
        }

        // 批量推送到ViewModel
        _viewModel.OnBatchTradeReceived(batch);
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