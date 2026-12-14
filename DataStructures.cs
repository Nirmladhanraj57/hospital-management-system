using System;
using System.Collections.Generic;

namespace HospitalManagementSystem
{
    // =========================================================================
    // 1. APPOINTMENT QUEUE (FIFO: First-In, First-Out)
    // =========================================================================
    /// <summary>
    /// Manages waiting appointments using the First-In, First-Out (FIFO) principle.
    /// The first patient to book an appointment is the first to be served.
    /// Big-O Complexity:
    ///   - Enqueue: O(1)
    ///   - Dequeue: O(1)
    ///   - Peek:    O(1)
    /// </summary>
    public class AppointmentQueue
    {
        private readonly Queue<Appointment> _queue = new Queue<Appointment>();

        // Add a new appointment to the rear of the queue - O(1)
        public void Enqueue(Appointment appointment)
        {
            if (appointment != null)
            {
                _queue.Enqueue(appointment);
            }
        }

        // Remove and return the appointment at the front of the queue - O(1)
        public Appointment? Dequeue()
        {
            if (_queue.Count == 0)
            {
                return null;
            }
            return _queue.Dequeue();
        }

        // View the appointment at the front without removing it - O(1)
        public Appointment? Peek()
        {
            if (_queue.Count == 0)
            {
                return null;
            }
            return _queue.Peek();
        }

        // Return all waiting appointments as a list for display - O(n) traversal
        public List<Appointment> GetAll()
        {
            return new List<Appointment>(_queue);
        }

        // Total number of appointments waiting in queue
        public int Count => _queue.Count;

        // Check whether the queue has no waiting appointments
        public bool IsEmpty => _queue.Count == 0;
    }

    // =========================================================================
    // 2. SINGLY LINKED LIST NODE (VisitNode)
    // =========================================================================
    /// <summary>
    /// A single node in the Singly Linked List for completed visit records.
    /// Contains the VisitRecord data and a reference to the next node.
    /// </summary>
    public class VisitNode
    {
        public VisitRecord Data { get; set; }
        public VisitNode? Next { get; set; }

        public VisitNode(VisitRecord data)
        {
            Data = data;
            Next = null;
        }
    }

    // =========================================================================
    // 3. SINGLY LINKED LIST (VisitHistory)
    // =========================================================================
    /// <summary>
    /// Custom Singly Linked List for maintaining completed patient visit history.
    /// Allows records to be added dynamically without fixed size limits.
    /// Operations:
    ///   - InsertAtHead: O(1)
    ///   - Traversal (GetAll): O(n)
    ///   - Search: O(n)
    ///   - Deletion: O(n)
    /// </summary>
    public class VisitHistory
    {
        public VisitNode? Head { get; private set; }
        private int _count = 0;

        public int Count => _count;

        public VisitHistory()
        {
            Head = null;
            _count = 0;
        }

        /// <summary>
        /// Insert a new visit record at the head of the linked list.
        /// Time Complexity: O(1) constant time (no element shifting).
        /// </summary>
        public void InsertAtHead(VisitRecord record)
        {
            VisitNode newNode = new VisitNode(record);
            newNode.Next = Head;
            Head = newNode;
            _count++;
        }

        /// <summary>
        /// Traverse the entire linked list from head to end and return all records.
        /// Time Complexity: O(n)
        /// </summary>
        public List<VisitRecord> GetAll()
        {
            List<VisitRecord> records = new List<VisitRecord>();
            VisitNode? current = Head;

            while (current != null)
            {
                records.Add(current.Data);
                current = current.Next;
            }

            return records;
        }

        /// <summary>
        /// Search for visit records by Patient ID using sequential list traversal.
        /// Time Complexity: O(n)
        /// </summary>
        public List<VisitRecord> SearchByPatientId(int patientId)
        {
            List<VisitRecord> results = new List<VisitRecord>();
            VisitNode? current = Head;

            while (current != null)
            {
                if (current.Data.PatientId == patientId)
                {
                    results.Add(current.Data);
                }
                current = current.Next;
            }

            return results;
        }

        /// <summary>
        /// Search for a single visit record by its unique Record ID.
        /// Time Complexity: O(n)
        /// </summary>
        public VisitRecord? SearchByRecordId(int recordId)
        {
            VisitNode? current = Head;

            while (current != null)
            {
                if (current.Data.RecordId == recordId)
                {
                    return current.Data;
                }
                current = current.Next;
            }

            return null;
        }

        /// <summary>
        /// Delete a specific visit record by Record ID.
        /// Traverses with a previous pointer to re-link nodes.
        /// Time Complexity: O(n)
        /// </summary>
        public bool DeleteByRecordId(int recordId)
        {
            if (Head == null)
            {
                return false;
            }

            // Case 1: The record to delete is at the head
            if (Head.Data.RecordId == recordId)
            {
                Head = Head.Next;
                _count--;
                return true;
            }

            // Case 2: The record is somewhere further down the list
            VisitNode? current = Head;
            VisitNode? previous = null;

            while (current != null && current.Data.RecordId != recordId)
            {
                previous = current;
                current = current.Next;
            }

            // If not found in the list
            if (current == null)
            {
                return false;
            }

            // Unlink current node
            previous!.Next = current.Next;
            _count--;
            return true;
        }
    }
}
