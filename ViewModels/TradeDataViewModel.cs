using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows.Input;
using System.Windows.Threading;
using WpfApp4_datagrid_big_data.Collections;
using WpfApp4_datagrid_big_data.Commands;
using WpfApp4_datagrid_big_data.Models;

namespace WpfApp4_datagrid_big_data
{
    public class TradeDataViewModel : INotifyPropertyChanged
    {
        private const int HOT_WINDOW_SIZE = 100000;
        private const int PAGE_SIZE = 100000;
        private const int BATCH_INTERVAL_MS = 100;

        private readonly LinkedList<TradeData> _allData;
        private readonly BulkObservableCollection<TradeData> _hotWindow;
        private readonly BulkObservableCollection<TradeData> _pageWindow;
        private readonly ConcurrentQueue<TradeData> _pendingQueue;
        private readonly DispatcherTimer _flushTimer;

        private long _globalIndex = 0;
        private int _totalPages;
        private int _currentPage;
        private long _totalCount;

        public TradeDataViewModel()
        {
            _allData = new LinkedList<TradeData>();
            _hotWindow = new BulkObservableCollection<TradeData>();
            _pageWindow = new BulkObservableCollection<TradeData>();
            _pendingQueue = new ConcurrentQueue<TradeData>();

            _flushTimer = new DispatcherTimer(DispatcherPriority.Normal);
            _flushTimer.Interval = TimeSpan.FromMilliseconds(BATCH_INTERVAL_MS);
            _flushTimer.Tick += OnFlushTimerTick;
            _flushTimer.Start();
        }

        public BulkObservableCollection<TradeData> HotWindow => _hotWindow;
        public BulkObservableCollection<TradeData> PageWindow => _pageWindow;

        public long TotalCount
        {
            get => _totalCount;
            private set
            {
                _totalCount = value;
                OnPropertyChanged();
                UpdatePagination();
            }
        }

        public int TotalPages
        {
            get => _totalPages;
            private set
            {
                _totalPages = value;
                OnPropertyChanged();
            }
        }

        public int CurrentPage
        {
            get => _currentPage;
            set
            {
                if (_currentPage != value && value > 0 && value <= _totalPages)
                {
                    _currentPage = value;
                    OnPropertyChanged();
                    LoadPage(value);
                }
            }
        }

        public string CurrentPageInfo
        {
            get
            {
                if (_currentPage == 0 || _totalPages == 0)
                    return "无数据";

                long startIndex = HOT_WINDOW_SIZE + (_currentPage - 1) * PAGE_SIZE + 1;
                long endIndex = Math.Min(startIndex + PAGE_SIZE - 1, _totalCount);

                return $"第 {_currentPage}/{_totalPages} 页 (第 {startIndex:N0} - {endIndex:N0} 条)";
            }
        }

        /// <summary>
        /// 单条数据接收（保留向后兼容）
        /// </summary>
        public void OnTradeReceived(TradeData trade)
        {
            trade.Index = Interlocked.Increment(ref _globalIndex);
            _pendingQueue.Enqueue(trade);
        }

        /// <summary>
        /// 批量数据接收（新增方法）
        /// </summary>
        public void OnBatchTradeReceived(List<TradeData> trades)
        {
            if (trades == null || trades.Count == 0) return;

            // 批量分配索引
            foreach (var trade in trades)
            {
                trade.Index = Interlocked.Increment(ref _globalIndex);
                _pendingQueue.Enqueue(trade);
            }
        }

        private void OnFlushTimerTick(object sender, EventArgs e)
        {
            if (_pendingQueue.IsEmpty) return;

            var batch = new List<TradeData>();
            while (_pendingQueue.TryDequeue(out var trade))
            {
                batch.Add(trade);
            }

            if (batch.Count == 0) return;

            // 批量添加到LinkedList
            foreach (var trade in batch)
            {
                _allData.AddFirst(trade);
            }

            TotalCount = _allData.Count;
            UpdateHotWindow(batch);
        }

        private void UpdateHotWindow(List<TradeData> newBatch)
        {
            // 如果热窗口数据不足，直接重建（初始化阶段）
            if (_hotWindow.Count < 10000)
            {
                RebuildHotWindow();
                return;
            }

            // 批量插入到前面
            _hotWindow.InsertRange(0, newBatch);

            // 移除超出部分
            int toRemove = _hotWindow.Count - HOT_WINDOW_SIZE;
            if (toRemove > 0)
            {
                _hotWindow.RemoveRange(_hotWindow.Count - toRemove, toRemove);
            }
        }

        private void RebuildHotWindow()
        {
            var items = _allData.Take(HOT_WINDOW_SIZE).ToList();

            _hotWindow.Clear();
            _hotWindow.AddRange(items);
        }

        private void UpdatePagination()
        {
            long coldDataCount = Math.Max(0, _totalCount - HOT_WINDOW_SIZE);
            TotalPages = (int)Math.Ceiling((double)coldDataCount / PAGE_SIZE);
        }

        public void LoadPage(int pageNumber)
        {
            if (pageNumber < 1 || pageNumber > _totalPages)
            {
                return;
            }

            long skipCount = HOT_WINDOW_SIZE + (pageNumber - 1) * PAGE_SIZE;

            var pageData = _allData
                .Skip((int)skipCount)
                .Take(PAGE_SIZE)
                .ToList();

            _pageWindow.Clear();
            _pageWindow.AddRange(pageData);

            OnPropertyChanged(nameof(CurrentPageInfo));
        }

        public ICommand FirstPageCommand => new RelayCommand(() => CurrentPage = 1);
        public ICommand PreviousPageCommand => new RelayCommand(() => CurrentPage--, () => _currentPage > 1);
        public ICommand NextPageCommand => new RelayCommand(() => CurrentPage++, () => _currentPage < _totalPages);
        public ICommand LastPageCommand => new RelayCommand(() => CurrentPage = _totalPages);
        public ICommand GoToPageCommand => new RelayCommand<int>(page => CurrentPage = page);

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}