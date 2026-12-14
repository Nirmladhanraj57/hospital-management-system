using System;
using System.Collections.Generic;

namespace HospitalManagementSystem
{
    /// <summary>
    /// Implements all required searching and sorting algorithms manually
    /// without relying on built-in C# sorting or searching library methods.
    /// </summary>
    public static class Algorithms
    {
        // =========================================================================
        // 1. LINEAR SEARCH
        // =========================================================================

        /// <summary>
        /// Linear Search: Searches for a patient by ID one-by-one sequentially.
        /// Time Complexity:
        ///   - Best Case:  O(1) (target found at first index)
        ///   - Worst Case: O(n) (target at end or not found)
        /// </summary>
        public static (Patient? Patient, int Comparisons) LinearSearchById(List<Patient> patients, int targetId)
        {
            int comparisons = 0;
            for (int i = 0; i < patients.Count; i++)
            {
                comparisons++;
                if (patients[i].PatientId == targetId)
                {
                    return (patients[i], comparisons);
                }
            }
            return (null, comparisons);
        }

        /// <summary>
        /// Linear Search: Searches for patients by name (case-insensitive substring or match).
        /// Time Complexity: O(n)
        /// </summary>
        public static (List<Patient> Matches, int Comparisons) LinearSearchByName(List<Patient> patients, string targetName)
        {
            int comparisons = 0;
            List<Patient> matches = new List<Patient>();

            if (string.IsNullOrWhiteSpace(targetName))
            {
                return (matches, comparisons);
            }

            string cleanTarget = targetName.Trim().ToLower();

            for (int i = 0; i < patients.Count; i++)
            {
                comparisons++;
                if (patients[i].Name.ToLower().Contains(cleanTarget))
                {
                    matches.Add(patients[i]);
                }
            }

            return (matches, comparisons);
        }

        // =========================================================================
        // 2. BINARY SEARCH
        // =========================================================================

        /// <summary>
        /// Binary Search: Searches for a patient by ID in a SORTED list by halving the search range.
        /// Precondition: List must be sorted by PatientId in ascending order.
        /// Time Complexity:
        ///   - Best Case:  O(1) (middle element is target)
        ///   - Worst Case: O(log n)
        /// </summary>
        public static (Patient? Patient, int Comparisons, int FoundIndex) BinarySearchById(List<Patient> sortedPatients, int targetId)
        {
            int comparisons = 0;
            int low = 0;
            int high = sortedPatients.Count - 1;

            while (low <= high)
            {
                int mid = low + (high - low) / 2;
                comparisons++;

                if (sortedPatients[mid].PatientId == targetId)
                {
                    return (sortedPatients[mid], comparisons, mid);
                }
                else if (sortedPatients[mid].PatientId < targetId)
                {
                    low = mid + 1; // Discard left half
                }
                else
                {
                    high = mid - 1; // Discard right half
                }
            }

            return (null, comparisons, -1);
        }

        // =========================================================================
        // 3. INSERTION SORT (Sort Patients by ID)
        // =========================================================================

        /// <summary>
        /// Insertion Sort: Sorts patients by Patient ID in ascending order.
        /// Inserts each element into its proper position in the already sorted left subarray.
        /// Time Complexity:
        ///   - Best Case:  O(n)   (when data is already sorted)
        ///   - Worst Case: O(n^2) (reverse sorted)
        /// </summary>
        public static List<Patient> InsertionSortById(List<Patient> inputList)
        {
            // Work on a copy of the list so original data is not unexpectedly mutated
            List<Patient> list = new List<Patient>(inputList);
            int n = list.Count;

            for (int i = 1; i < n; i++)
            {
                Patient key = list[i];
                int j = i - 1;

                // Shift elements of list[0..i-1] that have a greater PatientId to one position ahead
                while (j >= 0 && list[j].PatientId > key.PatientId)
                {
                    list[j + 1] = list[j];
                    j = j - 1;
                }
                list[j + 1] = key;
            }

            return list;
        }

        // =========================================================================
        // 4. SELECTION SORT (Sort Patients by Name A-Z)
        // =========================================================================

        /// <summary>
        /// Selection Sort: Sorts patients alphabetically by Name (A to Z).
        /// Repeatedly finds the minimum element from the unsorted part and puts it at the beginning.
        /// Time Complexity:
        ///   - Best Case:  O(n^2) (always performs n*(n-1)/2 comparisons)
        ///   - Worst Case: O(n^2)
        /// </summary>
        public static List<Patient> SelectionSortByName(List<Patient> inputList)
        {
            List<Patient> list = new List<Patient>(inputList);
            int n = list.Count;

            for (int i = 0; i < n - 1; i++)
            {
                int minIndex = i;

                for (int j = i + 1; j < n; j++)
                {
                    // Case-insensitive string comparison: returns negative if j comes before minIndex alphabetically
                    if (string.Compare(list[j].Name, list[minIndex].Name, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        minIndex = j;
                    }
                }

                // Swap the found minimum element with the first element of unsorted sublist
                if (minIndex != i)
                {
                    Patient temp = list[i];
                    list[i] = list[minIndex];
                    list[minIndex] = temp;
                }
            }

            return list;
        }

        // =========================================================================
        // 5. BUBBLE SORT WITH EARLY STOPPING (Sort Appointments by Time)
        // =========================================================================

        /// <summary>
        /// Bubble Sort: Sorts appointments by Appointment Time (earliest first).
        /// Uses early stopping: if no swaps occur during a full pass, the list is already sorted!
        /// Time Complexity:
        ///   - Best Case:  O(n)   (already sorted, stops after 1 pass)
        ///   - Worst Case: O(n^2) (reverse sorted)
        /// </summary>
        public static List<Appointment> BubbleSortByAppointmentTime(List<Appointment> inputList)
        {
            List<Appointment> list = new List<Appointment>(inputList);
            int n = list.Count;

            for (int i = 0; i < n - 1; i++)
            {
                bool swapped = false;

                for (int j = 0; j < n - i - 1; j++)
                {
                    if (list[j].AppointmentTime > list[j + 1].AppointmentTime)
                    {
                        // Swap adjacent elements
                        Appointment temp = list[j];
                        list[j] = list[j + 1];
                        list[j + 1] = temp;
                        swapped = true;
                    }
                }

                // Early stopping optimization: if no swaps took place, terminate early
                if (!swapped)
                {
                    break;
                }
            }

            return list;
        }

        /// <summary>
        /// Bubble Sort variant for Patients by ID with early stopping (used for benchmark comparisons).
        /// </summary>
        public static void BubbleSortPatientsInPlace(Patient[] arr)
        {
            int n = arr.Length;
            for (int i = 0; i < n - 1; i++)
            {
                bool swapped = false;
                for (int j = 0; j < n - i - 1; j++)
                {
                    if (arr[j].PatientId > arr[j + 1].PatientId)
                    {
                        Patient temp = arr[j];
                        arr[j] = arr[j + 1];
                        arr[j + 1] = temp;
                        swapped = true;
                    }
                }
                if (!swapped) break;
            }
        }

        /// <summary>
        /// Insertion Sort variant on raw Patient array (used for benchmark comparisons).
        /// </summary>
        public static void InsertionSortPatientsInPlace(Patient[] arr)
        {
            int n = arr.Length;
            for (int i = 1; i < n; i++)
            {
                Patient key = arr[i];
                int j = i - 1;
                while (j >= 0 && arr[j].PatientId > key.PatientId)
                {
                    arr[j + 1] = arr[j];
                    j--;
                }
                arr[j + 1] = key;
            }
        }

        /// <summary>
        /// Selection Sort variant on raw Patient array (used for benchmark comparisons).
        /// </summary>
        public static void SelectionSortPatientsInPlace(Patient[] arr)
        {
            int n = arr.Length;
            for (int i = 0; i < n - 1; i++)
            {
                int minIndex = i;
                for (int j = i + 1; j < n; j++)
                {
                    if (arr[j].PatientId < arr[minIndex].PatientId)
                    {
                        minIndex = j;
                    }
                }
                if (minIndex != i)
                {
                    Patient temp = arr[i];
                    arr[i] = arr[minIndex];
                    arr[minIndex] = temp;
                }
            }
        }
    }
}
