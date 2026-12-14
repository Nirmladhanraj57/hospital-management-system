using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace HospitalManagementSystem
{
    // Data transfer objects to return benchmark results cleanly to frontend
    public class SortingBenchmarkResult
    {
        public int RecordCount { get; set; }
        public double BubbleSortMs { get; set; }
        public double InsertionSortMs { get; set; }
        public double SelectionSortMs { get; set; }
    }

    public class SearchingBenchmarkResult
    {
        public int RecordCount { get; set; }
        public double LinearSearchMs { get; set; }
        public double BinarySearchMs { get; set; }
    }

    public class InsertionBenchmarkResult
    {
        public int RecordCount { get; set; }
        public double ArrayInsertFrontMs { get; set; }
        public double LinkedListInsertHeadMs { get; set; }
    }

    public class CompletePerformanceReport
    {
        public List<SortingBenchmarkResult> SortingResults { get; set; } = new List<SortingBenchmarkResult>();
        public List<SearchingBenchmarkResult> SearchingResults { get; set; } = new List<SearchingBenchmarkResult>();
        public List<InsertionBenchmarkResult> InsertionResults { get; set; } = new List<InsertionBenchmarkResult>();
        public int IterationsPerTest { get; set; } = 3;
        public DateTime TestedAt { get; set; } = DateTime.Now;
    }

    /// <summary>
    /// Executes real Stopwatch performance tests on 100, 1,000, and 5,000 records.
    /// Strict adherence to OEL report requirements:
    ///   - Measures real execution time using System.Diagnostics.Stopwatch
    ///   - Multiple iterations averaged for precision
    ///   - Identical dataset copies used for fair comparison
    ///   - Never generates fake numbers
    /// </summary>
    public class PerformanceTester
    {
        private static readonly int[] RecordSizes = { 100, 1000, 5000 };
        private const int Iterations = 3; // Run each test 3 times to compute average

        /// <summary>
        /// Generates a randomized array of Patient objects of specified size.
        /// </summary>
        private static Patient[] GenerateRandomPatients(int size, int seed = 42)
        {
            Random rng = new Random(seed);
            Patient[] patients = new Patient[size];

            // Generate unique random IDs by shuffling an array of indices or picking pseudo-random values
            HashSet<int> usedIds = new HashSet<int>();
            for (int i = 0; i < size; i++)
            {
                int id;
                do
                {
                    id = rng.Next(1, size * 20 + 100);
                } while (!usedIds.Add(id));

                string name = $"Patient_{id}";
                int age = rng.Next(1, 95);
                string contact = $"0300-{rng.Next(1000000, 9999999)}";
                patients[i] = new Patient(id, name, age, contact, "General Checkup");
            }

            return patients;
        }

        /// <summary>
        /// Creates a deep copy of a Patient array so each sorting algorithm receives identical unsorted input.
        /// </summary>
        private static Patient[] CloneArray(Patient[] source)
        {
            Patient[] dest = new Patient[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                dest[i] = new Patient
                {
                    PatientId = source[i].PatientId,
                    Name = source[i].Name,
                    Age = source[i].Age,
                    Contact = source[i].Contact,
                    BasicVisitDetails = source[i].BasicVisitDetails
                };
            }
            return dest;
        }

        /// <summary>
        /// Runs full benchmark test across 100, 1,000, and 5,000 records.
        /// Returns measured results formatted for the frontend tables.
        /// </summary>
        public CompletePerformanceReport RunAllBenchmarks()
        {
            var report = new CompletePerformanceReport
            {
                IterationsPerTest = Iterations,
                TestedAt = DateTime.Now
            };

            // JIT Warmup to ensure accurate Stopwatch timings
            WarmupJit();

            foreach (int size in RecordSizes)
            {
                // 1. Benchmark Sorting (Bubble vs Insertion vs Selection)
                report.SortingResults.Add(BenchmarkSorting(size));

                // 2. Benchmark Searching (Linear vs Binary)
                report.SearchingResults.Add(BenchmarkSearching(size));

                // 3. Benchmark Insertion (Array Front vs Linked List Head)
                report.InsertionResults.Add(BenchmarkInsertion(size));
            }

            return report;
        }

        // =========================================================================
        // SORTING BENCHMARK
        // =========================================================================
        private SortingBenchmarkResult BenchmarkSorting(int size)
        {
            double totalBubble = 0.0;
            double totalInsertion = 0.0;
            double totalSelection = 0.0;

            for (int iter = 0; iter < Iterations; iter++)
            {
                // Generate identical base dataset for this iteration
                Patient[] baseData = GenerateRandomPatients(size, seed: 1000 + iter * 17);

                // Copy 1 for Bubble Sort
                Patient[] bubbleData = CloneArray(baseData);
                Stopwatch swBubble = Stopwatch.StartNew();
                Algorithms.BubbleSortPatientsInPlace(bubbleData);
                swBubble.Stop();
                totalBubble += swBubble.Elapsed.TotalMilliseconds;

                // Copy 2 for Insertion Sort
                Patient[] insertionData = CloneArray(baseData);
                Stopwatch swInsertion = Stopwatch.StartNew();
                Algorithms.InsertionSortPatientsInPlace(insertionData);
                swInsertion.Stop();
                totalInsertion += swInsertion.Elapsed.TotalMilliseconds;

                // Copy 3 for Selection Sort
                Patient[] selectionData = CloneArray(baseData);
                Stopwatch swSelection = Stopwatch.StartNew();
                Algorithms.SelectionSortPatientsInPlace(selectionData);
                swSelection.Stop();
                totalSelection += swSelection.Elapsed.TotalMilliseconds;
            }

            return new SortingBenchmarkResult
            {
                RecordCount = size,
                BubbleSortMs = Math.Round(totalBubble / Iterations, 4),
                InsertionSortMs = Math.Round(totalInsertion / Iterations, 4),
                SelectionSortMs = Math.Round(totalSelection / Iterations, 4)
            };
        }

        // =========================================================================
        // SEARCHING BENCHMARK (Linear vs Binary)
        // =========================================================================
        private SearchingBenchmarkResult BenchmarkSearching(int size)
        {
            double totalLinear = 0.0;
            double totalBinary = 0.0;

            for (int iter = 0; iter < Iterations; iter++)
            {
                Patient[] baseData = GenerateRandomPatients(size, seed: 2000 + iter * 13);
                List<Patient> list = new List<Patient>(baseData);

                // Prepare sorted copy for Binary Search
                List<Patient> sortedList = Algorithms.InsertionSortById(list);

                // Choose 10 sample search targets (some present, some missing)
                int[] targetIds = new int[10];
                targetIds[0] = baseData[0].PatientId;                   // first item
                targetIds[1] = baseData[size / 2].PatientId;             // middle item
                targetIds[2] = baseData[size - 1].PatientId;             // last item
                targetIds[3] = 99999999;                                 // missing item
                for (int t = 4; t < 10; t++)
                {
                    targetIds[t] = baseData[(t * (size / 10)) % size].PatientId;
                }

                // 1. Measure Linear Search across targets
                Stopwatch swLinear = Stopwatch.StartNew();
                for (int rep = 0; rep < 50; rep++) // repeat search loop to get measurable millisecond values
                {
                    for (int t = 0; t < targetIds.Length; t++)
                    {
                        Algorithms.LinearSearchById(list, targetIds[t]);
                    }
                }
                swLinear.Stop();
                totalLinear += (swLinear.Elapsed.TotalMilliseconds / (50.0 * targetIds.Length));

                // 2. Measure Binary Search across exact same targets
                Stopwatch swBinary = Stopwatch.StartNew();
                for (int rep = 0; rep < 50; rep++)
                {
                    for (int t = 0; t < targetIds.Length; t++)
                    {
                        Algorithms.BinarySearchById(sortedList, targetIds[t]);
                    }
                }
                swBinary.Stop();
                totalBinary += (swBinary.Elapsed.TotalMilliseconds / (50.0 * targetIds.Length));
            }

            return new SearchingBenchmarkResult
            {
                RecordCount = size,
                LinearSearchMs = Math.Round(totalLinear / Iterations, 5),
                BinarySearchMs = Math.Round(totalBinary / Iterations, 5)
            };
        }

        // =========================================================================
        // INSERTION BENCHMARK (Array Front vs Linked List Head)
        // =========================================================================
        private InsertionBenchmarkResult BenchmarkInsertion(int size)
        {
            double totalArrayFront = 0.0;
            double totalLinkedListHead = 0.0;

            const int InsertOperations = 100; // Number of insertions to perform

            for (int iter = 0; iter < Iterations; iter++)
            {
                // Setup existing array of 'size'
                int[] existingArray = new int[size + InsertOperations];
                for (int i = 0; i < size; i++) existingArray[i] = i + 1;

                // 1. Measure Array Insert at Front (Index 0 requires shifting all elements right - O(n))
                Stopwatch swArray = Stopwatch.StartNew();
                int currentLen = size;
                for (int op = 0; op < InsertOperations; op++)
                {
                    // Shift elements right by 1
                    for (int j = currentLen; j > 0; j--)
                    {
                        existingArray[j] = existingArray[j - 1];
                    }
                    existingArray[0] = 9999 + op;
                    currentLen++;
                }
                swArray.Stop();
                totalArrayFront += swArray.Elapsed.TotalMilliseconds;

                // 2. Measure Singly Linked List Insert at Head (O(1) pointer update - no shifting)
                VisitHistory historyList = new VisitHistory();
                for (int i = 0; i < size; i++)
                {
                    historyList.InsertAtHead(new VisitRecord(i, i, "Warmup", "Dr", "Diag", "Notes"));
                }

                Stopwatch swLinked = Stopwatch.StartNew();
                for (int op = 0; op < InsertOperations; op++)
                {
                    historyList.InsertAtHead(new VisitRecord(size + op, size + op, "Test", "Dr", "Diag", "Notes"));
                }
                swLinked.Stop();
                totalLinkedListHead += swLinked.Elapsed.TotalMilliseconds;
            }

            return new InsertionBenchmarkResult
            {
                RecordCount = size,
                ArrayInsertFrontMs = Math.Round(totalArrayFront / Iterations, 4),
                LinkedListInsertHeadMs = Math.Round(totalLinkedListHead / Iterations, 4)
            };
        }

        /// <summary>
        /// JIT warmup ensures methods are pre-compiled by the runtime before Stopwatch timing.
        /// </summary>
        private static void WarmupJit()
        {
            Patient[] sample = GenerateRandomPatients(10, 1);
            Algorithms.BubbleSortPatientsInPlace(CloneArray(sample));
            Algorithms.InsertionSortPatientsInPlace(CloneArray(sample));
            Algorithms.SelectionSortPatientsInPlace(CloneArray(sample));
        }
    }
}
