using System;
using System.Diagnostics;
using System.Threading;

namespace LR4_2_3kyrs_Novikova_BAI24;

public class ArraySorter
{
    private long _totalComparisons;
    private readonly object _locker = new object();

    // Общий счётчик сравнений
    public long TotalComparisons
    {
        get
        {
            lock (_locker)
                return _totalComparisons;
        }
    }

    // Сброс общего счётчика
    public void ResetComparisons()
    {
        lock (_locker)
            _totalComparisons = 0;
    }

    // Проверка отмены и вычисление прогресса
    private static Action<int, int> CreateProgressCheck(
        CancellationToken token, IProgress<double> progress)
    {
        int last = -1;

        return (done, count) =>
        {
            token.ThrowIfCancellationRequested();

            int percent =
                (int)(100L * done / Math.Max(1, count));

            if (percent != last)
            {
                last = percent;
                progress?.Report(percent);
            }
        };
    }

    // Генерация случайного массива
    public int[] GenerateRandomArray(int size)
    {
        Random rand = new Random();
        int[] array = new int[size];

        for (int i = 0; i < size; i++)
            array[i] = rand.Next(1000);

        return array;
    }

    // Создание копии массива
    private int[] CopyArray(int[] source)
    {
        int[] copy = new int[source.Length];
        Array.Copy(source, copy, source.Length);
        return copy;
    }

    // Пузырьковая сортировка
    public (int[] SortedArray, long Comparisons,
        double ElapsedMilliseconds) BubbleSort(
        int[] originalArray,
        CancellationToken token,
        IProgress<double> progress)
    {
        var Check = CreateProgressCheck(token, progress);

        Check(0, originalArray.Length);

        int[] array = CopyArray(originalArray);

        long comparisons = 0;

        var watch = Stopwatch.StartNew();

        for (int i = 0; i < array.Length - 1; i++)
        {
            Check(i, array.Length - 1);

            for (int j = 0; j < array.Length - 1 - i; j++)
            {
                if ((comparisons & 4095) == 0)
                    token.ThrowIfCancellationRequested();

                comparisons++;

                if (array[j] > array[j + 1])
                {
                    int temp = array[j];
                    array[j] = array[j + 1];
                    array[j + 1] = temp;
                }
            }
        }

        Check(1, 1);

        watch.Stop();

        lock (_locker)
        {
            _totalComparisons += comparisons;
        }

        return (array, comparisons,
            watch.Elapsed.TotalMilliseconds);
    }

    // Быстрая сортировка
    public (int[] SortedArray, long Comparisons,
        double ElapsedMilliseconds) QuickSort(
        int[] originalArray,
        CancellationToken token,
        IProgress<double> progress)
    {
        var Check = CreateProgressCheck(token, progress);

        Check(0, originalArray.Length);

        int[] array = CopyArray(originalArray);

        long comparisons = 0;
        int partitions = 0;

        var watch = Stopwatch.StartNew();

        QuickSortRecursive(array, 0, array.Length - 1,
            ref comparisons, ref partitions, Check, token);

        Check(1, 1);

        watch.Stop();

        lock (_locker)
        {
            _totalComparisons += comparisons;
        }

        return (array, comparisons,
            watch.Elapsed.TotalMilliseconds);
    }

    // Рекурсивное разделение с защитой стека
    private void QuickSortRecursive(
        int[] arr, int left, int right,
        ref long comparisons,
        ref int partitions,
        Action<int, int> Check,
        CancellationToken token)
    {
        while (left < right)
        {
            token.ThrowIfCancellationRequested();

            int pivotIndex = Partition(arr, left, right,
                ref comparisons, token);

            Check(++partitions, arr.Length);

            // Рекурсивно сортируем меньшую часть
            if (pivotIndex - left < right - pivotIndex)
            {
                QuickSortRecursive(
                    arr, left, pivotIndex - 1,
                    ref comparisons, ref partitions,
                    Check, token);

                // Большую часть сортируем циклом
                left = pivotIndex + 1;
            }
            else
            {
                QuickSortRecursive(
                    arr, pivotIndex + 1, right,
                    ref comparisons, ref partitions,
                    Check, token);

                right = pivotIndex - 1;
            }
        }
    }

    // Разделение относительно опорного элемента
    private int Partition(
        int[] arr, int left, int right,
        ref long comparisons,
        CancellationToken token)
    {
        int pivot = arr[right];
        int i = left - 1;

        for (int j = left; j < right; j++)
        {
            if ((comparisons & 4095) == 0)
                token.ThrowIfCancellationRequested();

            comparisons++;

            if (arr[j] < pivot)
            {
                i++;

                int temp = arr[i];
                arr[i] = arr[j];
                arr[j] = temp;
            }
        }

        int temp1 = arr[i + 1];
        arr[i + 1] = arr[right];
        arr[right] = temp1;

        return i + 1;
    }

    // Сортировка вставками
    public (int[] SortedArray, long Comparisons,
        double ElapsedMilliseconds) InsertionSort(
        int[] originalArray,
        CancellationToken token,
        IProgress<double> progress)
    {
        var Check = CreateProgressCheck(token, progress);

        Check(0, originalArray.Length);

        int[] array = CopyArray(originalArray);

        long comparisons = 0;

        var watch = Stopwatch.StartNew();

        for (int i = 1; i < array.Length; i++)
        {
            Check(i, array.Length);

            int key = array[i];
            int j = i - 1;

            while (j >= 0 && array[j] > key)
            {
                if ((comparisons & 4095) == 0)
                    token.ThrowIfCancellationRequested();

                comparisons++;

                array[j + 1] = array[j];

                j--;
            }

            if (j >= 0)
                comparisons++;

            array[j + 1] = key;
        }

        Check(1, 1);

        watch.Stop();

        lock (_locker)
        {
            _totalComparisons += comparisons;
        }

        return (array, comparisons,
            watch.Elapsed.TotalMilliseconds);
    }

    // Шейкерная сортировка
    public (int[] SortedArray, long Comparisons,
        double ElapsedMilliseconds) ShakerSort(
        int[] originalArray,
        CancellationToken token,
        IProgress<double> progress)
    {
        var Check = CreateProgressCheck(token, progress);

        Check(0, originalArray.Length);

        int[] array = CopyArray(originalArray);

        long comparisons = 0;

        var watch = Stopwatch.StartNew();

        int left = 0;
        int right = array.Length - 1;

        while (left < right)
        {
            Check(left + array.Length - 1 - right,
                array.Length);

            // Проход слева направо
            for (int j = left; j < right; j++)
            {
                if ((comparisons & 4095) == 0)
                    token.ThrowIfCancellationRequested();

                comparisons++;

                if (array[j] > array[j + 1])
                {
                    (array[j], array[j + 1]) =
                        (array[j + 1], array[j]);
                }
            }

            right--;

            // Проход справа налево
            for (int j = right; j > left; j--)
            {
                if ((comparisons & 4095) == 0)
                    token.ThrowIfCancellationRequested();

                comparisons++;

                if (array[j - 1] > array[j])
                {
                    (array[j - 1], array[j]) =
                        (array[j], array[j - 1]);
                }
            }

            left++;
        }

        Check(1, 1);

        watch.Stop();

        lock (_locker)
        {
            _totalComparisons += comparisons;
        }

        return (array, comparisons,
            watch.Elapsed.TotalMilliseconds);
    }
}