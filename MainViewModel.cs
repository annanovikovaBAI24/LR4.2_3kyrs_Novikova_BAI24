using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace LR4_2_3kyrs_Novikova_BAI24;

public partial class MainViewModel : ObservableObject
{
    // Объект модели
    private readonly ArraySorter _sorter = new();

    // Исходный массив
    private int[] _originalArray;

    // Источник отмены всех сортировок
    private CancellationTokenSource _cts = new();

    // Секундомер общего времени
    private readonly Stopwatch _elapsed = new();

    // Количество незавершённых сортировок
    private int _running;

    // Выполняется ли серия сортировок
    private bool _batchRunning;

    // Выполняется ли генерация массива
    private bool _generating;

    // Возникла ли ошибка при выполнении
    private bool _batchFailed;

    // Максимальный размер массива
    private const int MaxArraySize = 50000;

    // Наблюдаемые свойства
    [ObservableProperty]
    private int _arraySize = 1000;

    // 0 — Task, 1 — BackgroundWorker
    [ObservableProperty]
    private int _selectedMode = 0;

    [ObservableProperty]
    private string _originalArrayString;

    [ObservableProperty]
    private string _bubbleSortResult;

    [ObservableProperty]
    private string _quickSortResult;

    [ObservableProperty]
    private string _insertionSortResult;

    [ObservableProperty]
    private string _shakerSortResult;

    [ObservableProperty]
    private string _totalComparisons =
        "Общее число сравнений: 0";

    // Прогресс каждой сортировки
    [ObservableProperty]
    private double _bubbleProgress;

    [ObservableProperty]
    private double _quickProgress;

    [ObservableProperty]
    private double _insertionProgress;

    [ObservableProperty]
    private double _shakerProgress;

    // Общее время
    [ObservableProperty]
    private string _batchTime;

    // Время выполнения через Task
    [ObservableProperty]
    private string _taskParallelTime = "—";

    [ObservableProperty]
    private string _taskSequentialTime = "—";

    // Время выполнения через BackgroundWorker
    [ObservableProperty]
    private string _workerParallelTime = "—";

    [ObservableProperty]
    private string _workerSequentialTime = "—";

    // Можно ли переключать способ выполнения
    public bool CanChangeMode =>
        !_generating
        && !_batchRunning
        && _running == 0;

    // Асинхронные команды
    public IAsyncRelayCommand GenerateArrayCommand { get; }
    public IAsyncRelayCommand BubbleSortCommand { get; }
    public IAsyncRelayCommand QuickSortCommand { get; }
    public IAsyncRelayCommand InsertionSortCommand { get; }
    public IAsyncRelayCommand ShakerSortCommand { get; }
    public IAsyncRelayCommand RunParallelCommand { get; }
    public IAsyncRelayCommand RunSequentialCommand { get; }

    // Команда отмены
    public IRelayCommand CancelAllCommand { get; }

    public MainViewModel()
    {
        GenerateArrayCommand = new AsyncRelayCommand(
            GenerateArrayAsync, CanGenerateArray);

        BubbleSortCommand = new AsyncRelayCommand(
            BubbleSortAsync, CanSortBubble);

        QuickSortCommand = new AsyncRelayCommand(
            QuickSortAsync, CanSortQuick);

        InsertionSortCommand = new AsyncRelayCommand(
            InsertionSortAsync, CanSortInsertion);

        ShakerSortCommand = new AsyncRelayCommand(
            ShakerSortAsync, CanSortShaker);

        RunParallelCommand = new AsyncRelayCommand(
            RunParallelAsync, CanRunAll);

        RunSequentialCommand = new AsyncRelayCommand(
            RunSequentialAsync, CanRunAll);

        CancelAllCommand = new RelayCommand(
            CancelAll, CanCancel);
    }

    // Условия генерации массива
    private bool CanGenerateArray() =>
        !_generating
        && !_batchRunning
        && _running == 0
        && ArraySize > 0
        && ArraySize <= MaxArraySize;

    // Можно ли запустить сортировку
    private bool CanSort() =>
        _originalArray != null
        && !_generating
        && !_batchRunning
        && !_cts.IsCancellationRequested;

    private bool CanSortBubble() =>
        CanSort() && !BubbleSortCommand.IsRunning;

    private bool CanSortQuick() =>
        CanSort() && !QuickSortCommand.IsRunning;

    private bool CanSortInsertion() =>
        CanSort() && !InsertionSortCommand.IsRunning;

    private bool CanSortShaker() =>
        CanSort() && !ShakerSortCommand.IsRunning;

    // Условия запуска всех сортировок
    private bool CanRunAll() =>
        CanSort() && _running == 0;

    // Условия доступности кнопки отмены
    private bool CanCancel() =>
        (_running > 0 || _batchRunning)
        && !_cts.IsCancellationRequested;

    // При изменении размера массива
    partial void OnArraySizeChanged(int value)
    {
        GenerateArrayCommand.NotifyCanExecuteChanged();
    }

    // Обновление доступности кнопок
    private void RefreshControls()
    {
        GenerateArrayCommand.NotifyCanExecuteChanged();
        BubbleSortCommand.NotifyCanExecuteChanged();
        QuickSortCommand.NotifyCanExecuteChanged();
        InsertionSortCommand.NotifyCanExecuteChanged();
        ShakerSortCommand.NotifyCanExecuteChanged();
        RunParallelCommand.NotifyCanExecuteChanged();
        RunSequentialCommand.NotifyCanExecuteChanged();
        CancelAllCommand.NotifyCanExecuteChanged();

        OnPropertyChanged(nameof(CanChangeMode));
    }

    // Асинхронная генерация массива
    private async Task GenerateArrayAsync()
    {
        _generating = true;

        RefreshControls();

        try
        {
            int size = ArraySize;

            _originalArray = await Task.Run(() =>
                _sorter.GenerateRandomArray(size));

            OriginalArrayString =
                $"Исходный массив ({size}): " +
                string.Join(", ", _originalArray.Take(20))
                + (size > 20 ? "..." : "");

            ResetResults();

            BatchTime = null;

            // Новый массив — новое сравнение
            TaskParallelTime = "—";
            TaskSequentialTime = "—";
            WorkerParallelTime = "—";
            WorkerSequentialTime = "—";
        }
        catch (Exception ex)
        {
            BatchTime = $"Ошибка генерации: {ex.Message}";
        }
        finally
        {
            _generating = false;

            RefreshControls();
        }
    }

    // Сброс результатов сортировок
    private void ResetResults()
    {
        BubbleSortResult = QuickSortResult =
            InsertionSortResult = ShakerSortResult = null;

        BubbleProgress = QuickProgress =
            InsertionProgress = ShakerProgress = 0;

        _sorter.ResetComparisons();

        UpdateTotalComparisons();
    }

    // Передача прогресса в BackgroundWorker
    private class WorkerProgress : IProgress<double>
    {
        private readonly BackgroundWorker _worker;

        public WorkerProgress(BackgroundWorker worker)
        {
            _worker = worker;
        }

        public void Report(double value)
        {
            _worker.ReportProgress((int)value);
        }
    }

    // Универсальный запуск через BackgroundWorker
    private static Task<T> RunWorkerAsync<T>(
        Func<IProgress<double>, T> work,
        Action<double> setProgress,
        CancellationToken token)
    {
        var worker = new BackgroundWorker
        {
            WorkerReportsProgress = true,
            WorkerSupportsCancellation = true
        };

        // Объект для передачи результата BackgroundWorker
        var completion = new TaskCompletionSource<T>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        // Выполнение вычислений в фоновом потоке
        worker.DoWork += (sender, e) =>
        {
            try
            {
                token.ThrowIfCancellationRequested();

                e.Result = work(new WorkerProgress(worker));

                token.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException)
            {
                e.Cancel = true;
            }
        };

        // Обновление прогресса в UI
        worker.ProgressChanged += (sender, e) =>
        {
            setProgress(e.ProgressPercentage);
        };

        // Связываем общий токен отмены с BackgroundWorker
        var registration = token.Register(() =>
            worker.CancelAsync());

        // Обработка завершения
        worker.RunWorkerCompleted += (sender, e) =>
        {
            registration.Dispose();

            worker.Dispose();

            if (e.Error != null)
            {
                completion.TrySetException(e.Error);
            }
            else if (e.Cancelled || token.IsCancellationRequested)
            {
                completion.TrySetCanceled(token);
            }
            else
            {
                completion.TrySetResult((T)e.Result);
            }
        };

        // Запуск фоновой операции
        try
        {
            worker.RunWorkerAsync();
        }
        catch (Exception ex)
        {
            registration.Dispose();
            worker.Dispose();

            completion.TrySetException(ex);
        }

        return completion.Task;
    }

    // Общий метод запуска одной сортировки
    private async Task RunSortAsync(
        string name,
        Func<int[], CancellationToken, IProgress<double>,
            (int[] SortedArray, long Comparisons,
            double ElapsedMilliseconds)> sort,
        Action<string> setResult,
        Action<double> setProgress)
    {
        // Если это первая отдельная сортировка
        if (_running == 0 && !_batchRunning)
        {
            _batchFailed = false;

            _elapsed.Restart();

            BatchTime = "Выполняется...";
        }

        _running++;

        setResult("Сортируется...");
        setProgress(0);

        RefreshControls();

        CancellationToken token = _cts.Token;

        try
        {
            (int[] SortedArray, long Comparisons,
                double ElapsedMilliseconds) result;

            // Выбираем механизм выполнения
            if (SelectedMode == 0)
            {
                // Выполнение через Task
                IProgress<double> progress =
                    new Progress<double>(setProgress);

                result = await Task.Run(() =>
                    sort(_originalArray, token, progress),
                    token);
            }
            else
            {
                // Выполнение через BackgroundWorker
                result = await RunWorkerAsync(
                    progress =>
                        sort(_originalArray, token, progress),
                    setProgress,
                    token);
            }

            setProgress(100);

            setResult(
                $"{name}: {FormatArray(result.SortedArray)}, " +
                $"время: {result.ElapsedMilliseconds:F2} мс, " +
                $"сравнений: {result.Comparisons}");

            UpdateTotalComparisons();
        }
        catch (OperationCanceledException)
        {
            setResult("Прервано");
        }
        catch (Exception ex)
        {
            _batchFailed = true;

            setResult($"Ошибка: {ex.Message}");
        }
        finally
        {
            _running--;

            UpdateTotalComparisons();

            // Если все отдельные сортировки завершены
            if (_running == 0 && !_batchRunning)
                FinishBatch();

            RefreshControls();
        }
    }

    // Запуск пузырьковой сортировки
    private async Task BubbleSortAsync()
    {
        await RunSortAsync(
            "Пузырьковая",
            _sorter.BubbleSort,
            text => BubbleSortResult = text,
            p => BubbleProgress = p);
    }

    // Запуск быстрой сортировки
    private async Task QuickSortAsync()
    {
        await RunSortAsync(
            "Быстрая",
            _sorter.QuickSort,
            text => QuickSortResult = text,
            p => QuickProgress = p);
    }

    // Запуск сортировки вставками
    private async Task InsertionSortAsync()
    {
        await RunSortAsync(
            "Вставками",
            _sorter.InsertionSort,
            text => InsertionSortResult = text,
            p => InsertionProgress = p);
    }

    // Запуск шейкерной сортировки
    private async Task ShakerSortAsync()
    {
        await RunSortAsync(
            "Шейкерная",
            _sorter.ShakerSort,
            text => ShakerSortResult = text,
            p => ShakerProgress = p);
    }

    // Параллельный запуск всех сортировок
    private async Task RunParallelAsync()
    {
        BeginBatch();

        try
        {
            await Task.WhenAll(
                BubbleSortAsync(),
                QuickSortAsync(),
                InsertionSortAsync(),
                ShakerSortAsync());
        }
        finally
        {
            FinishBatch(true);
        }
    }

    // Последовательный запуск всех сортировок
    private async Task RunSequentialAsync()
    {
        BeginBatch();

        try
        {
            await BubbleSortAsync();

            if (!_cts.IsCancellationRequested)
                await QuickSortAsync();

            if (!_cts.IsCancellationRequested)
                await InsertionSortAsync();

            if (!_cts.IsCancellationRequested)
                await ShakerSortAsync();
        }
        finally
        {
            FinishBatch(false);
        }
    }

    // Подготовка серии сортировок
    private void BeginBatch()
    {
        _batchRunning = true;
        _batchFailed = false;

        ResetResults();

        _elapsed.Restart();

        BatchTime = "Выполняется...";

        RefreshControls();
    }

    // Завершение серии сортировок
    private void FinishBatch(bool? parallel = null)
    {
        _elapsed.Stop();

        bool cancelled = _cts.IsCancellationRequested;

        string time =
            $"{_elapsed.Elapsed.TotalMilliseconds:F2} мс";

        string result = cancelled
            ? "Прервано"
            : _batchFailed
                ? "Ошибка"
                : time;

        BatchTime = cancelled
            ? $"Прервано. Время: {time}"
            : _batchFailed
                ? "Выполнение завершилось с ошибкой"
                : $"Общее время: {time}";

        // Сохраняем результаты сравнения
        if (SelectedMode == 0)
        {
            // Результаты Task
            if (parallel == true)
                TaskParallelTime = result;

            else if (parallel == false)
                TaskSequentialTime = result;
        }
        else
        {
            // Результаты BackgroundWorker
            if (parallel == true)
                WorkerParallelTime = result;

            else if (parallel == false)
                WorkerSequentialTime = result;
        }

        // Освобождаем старый источник отмены
        _cts.Dispose();

        // Создаём новый источник отмены
        _cts = new CancellationTokenSource();

        _batchRunning = false;

        RefreshControls();
    }

    // Отмена всех сортировок
    private void CancelAll()
    {
        _cts.Cancel();

        RefreshControls();
    }

    // Обновление общего счётчика сравнений
    private void UpdateTotalComparisons()
    {
        TotalComparisons =
            $"Общее число сравнений: {_sorter.TotalComparisons}";
    }

    // Преобразование массива в строку
    private string FormatArray(int[] arr)
    {
        return arr.Length <= 10
            ? string.Join(", ", arr)
            : string.Join(", ", arr.Take(5)) + "...";
    }
}