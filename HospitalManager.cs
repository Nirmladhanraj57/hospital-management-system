using System;
using System.Collections.Generic;
using System.Linq;

namespace HospitalManagementSystem
{
    /// <summary>
    /// Central manager for all hospital business operations.
    /// Manages:
    ///   1. Registered Patients (List<Patient> with duplicate ID prevention)
    ///   2. Fixed Array of 20 Beds (Bed[20] with direct index mapping)
    ///   3. Waiting Appointments (FIFO Queue)
    ///   4. Completed Visit History (Singly Linked List)
    /// </summary>
    public class HospitalManager
    {
        // 1. In-memory list of registered patients
        private readonly List<Patient> _patients = new List<Patient>();

        // 2. Fixed array of 20 beds (indices 0 to 19 map to Bed Numbers 1 to 20)
        private readonly Bed[] _beds = new Bed[20];

        // 3. FIFO Queue for waiting appointments
        private readonly AppointmentQueue _appointmentQueue = new AppointmentQueue();

        // 4. Singly Linked List for completed visit records
        private readonly VisitHistory _visitHistory = new VisitHistory();

        // Auto-increment counters for IDs
        private int _nextAppointmentId = 101;
        private int _nextRecordId = 501;

        public HospitalManager()
        {
            // Initialize the fixed array of 20 beds (Bed numbers 1 to 20)
            for (int i = 0; i < _beds.Length; i++)
            {
                _beds[i] = new Bed(i + 1);
            }

            // Seed initial realistic sample data
            SeedSampleData();
        }

        // =========================================================================
        // A. PATIENT REGISTRATION & MANAGEMENT
        // =========================================================================

        /// <summary>
        /// Registers a new patient after validating input and verifying uniqueness of ID.
        /// </summary>
        public (bool Success, string Message, Patient? Patient) RegisterPatient(int id, string name, int age, string contact, string details)
        {
            // Validation 1: ID must be a positive integer
            if (id <= 0)
            {
                return (false, "Error: Patient ID must be a positive integer greater than 0.", null);
            }

            // Validation 2: Reject empty/whitespace name
            if (string.IsNullOrWhiteSpace(name))
            {
                return (false, "Error: Patient name cannot be empty.", null);
            }

            // Validation 3: Valid age range
            if (age <= 0 || age > 130)
            {
                return (false, "Error: Patient age must be between 1 and 130 years.", null);
            }

            // Validation 4: Contact cannot be empty
            if (string.IsNullOrWhiteSpace(contact))
            {
                return (false, "Error: Contact number cannot be empty.", null);
            }

            // Validation 5: Check for duplicate patient ID (Linear scan - O(n))
            for (int i = 0; i < _patients.Count; i++)
            {
                if (_patients[i].PatientId == id)
                {
                    return (false, $"Error: Patient ID {id} is already registered to '{_patients[i].Name}'. Duplicate IDs are not allowed.", null);
                }
            }

            // Create and append patient record
            Patient newPatient = new Patient(id, name.Trim(), age, contact.Trim(), details?.Trim() ?? "General Consultation");
            _patients.Add(newPatient);

            return (true, $"Patient '{newPatient.Name}' (ID: {newPatient.PatientId}) registered successfully!", newPatient);
        }

        /// <summary>
        /// Returns all registered patients.
        /// </summary>
        public List<Patient> GetAllPatients()
        {
            return new List<Patient>(_patients);
        }

        /// <summary>
        /// Find a patient by ID (O(n)).
        /// </summary>
        public Patient? GetPatientById(int id)
        {
            for (int i = 0; i < _patients.Count; i++)
            {
                if (_patients[i].PatientId == id)
                {
                    return _patients[i];
                }
            }
            return null;
        }

        // =========================================================================
        // B. BED MANAGEMENT (Fixed Array of 20 Beds)
        // =========================================================================

        /// <summary>
        /// Returns the array of all 20 hospital beds.
        /// </summary>
        public Bed[] GetAllBeds()
        {
            // Return copy array of beds
            Bed[] copy = new Bed[_beds.Length];
            for (int i = 0; i < _beds.Length; i++)
            {
                copy[i] = new Bed
                {
                    BedNumber = _beds[i].BedNumber,
                    IsOccupied = _beds[i].IsOccupied,
                    AssignedPatientId = _beds[i].AssignedPatientId,
                    AssignedPatientName = _beds[i].AssignedPatientName
                };
            }
            return copy;
        }

        /// <summary>
        /// Allocates the first available bed to a registered patient.
        /// Time Complexity: O(b) where b = 20 (constant bound).
        /// </summary>
        public (bool Success, string Message, Bed? Bed) AllocateFirstAvailableBed(int patientId)
        {
            // 1. Verify patient exists
            Patient? patient = GetPatientById(patientId);
            if (patient == null)
            {
                return (false, $"Error: Patient with ID {patientId} is not registered in the system.", null);
            }

            // 2. Check if this patient already occupies a bed
            for (int i = 0; i < _beds.Length; i++)
            {
                if (_beds[i].IsOccupied && _beds[i].AssignedPatientId == patientId)
                {
                    return (false, $"Error: Patient '{patient.Name}' (ID: {patientId}) is already assigned to Bed #{_beds[i].BedNumber}.", null);
                }
            }

            // 3. Scan for the first free bed (Bed 1 to 20)
            for (int i = 0; i < _beds.Length; i++)
            {
                if (!_beds[i].IsOccupied)
                {
                    _beds[i].IsOccupied = true;
                    _beds[i].AssignedPatientId = patient.PatientId;
                    _beds[i].AssignedPatientName = patient.Name;

                    return (true, $"Bed #{_beds[i].BedNumber} successfully allocated to Patient '{patient.Name}' (ID: {patient.PatientId}).", _beds[i]);
                }
            }

            // 4. All beds occupied
            return (false, "Error: All 20 hospital beds are currently occupied! No bed is available.", null);
        }

        /// <summary>
        /// Releases an occupied bed by Bed Number (1 to 20).
        /// Time Complexity: O(1) via direct array index mapping (bedNumber - 1).
        /// </summary>
        public (bool Success, string Message) ReleaseBed(int bedNumber)
        {
            // Bounds check
            if (bedNumber < 1 || bedNumber > 20)
            {
                return (false, $"Error: Invalid Bed Number {bedNumber}. Bed numbers must be between 1 and 20.");
            }

            // Direct array index mapping: BedNumber maps to index (bedNumber - 1) - O(1)
            int index = bedNumber - 1;
            Bed bed = _beds[index];

            if (!bed.IsOccupied)
            {
                return (false, $"Error: Bed #{bedNumber} is already vacant. Cannot release an empty bed.");
            }

            string previousPatient = bed.AssignedPatientName ?? $"Patient ID {bed.AssignedPatientId}";
            int? patientId = bed.AssignedPatientId;

            // Reset bed status to available
            bed.IsOccupied = false;
            bed.AssignedPatientId = null;
            bed.AssignedPatientName = null;

            // Optional: Automatically add a discharge record to visit history
            if (patientId.HasValue)
            {
                AddVisitRecord(patientId.Value, previousPatient, "Dr. On-Duty", "Inpatient Discharge", $"Discharged from Bed #{bedNumber}");
            }

            return (true, $"Bed #{bedNumber} previously occupied by '{previousPatient}' has been released and is now Available.");
        }

        // =========================================================================
        // C. APPOINTMENT MANAGEMENT (FIFO Queue)
        // =========================================================================

        /// <summary>
        /// Books an appointment for a patient and enqueues them at the rear of the Queue.
        /// Time Complexity: O(1)
        /// </summary>
        public (bool Success, string Message, Appointment? Appointment) BookAppointment(int patientId, string department, DateTime? appointmentTime)
        {
            Patient? patient = GetPatientById(patientId);
            if (patient == null)
            {
                return (false, $"Error: Patient with ID {patientId} is not registered.", null);
            }

            if (string.IsNullOrWhiteSpace(department))
            {
                department = "General OPD";
            }

            DateTime time = appointmentTime ?? DateTime.Now.AddMinutes(_appointmentQueue.Count * 20);

            Appointment appt = new Appointment(_nextAppointmentId++, patient.PatientId, patient.Name, time, department);
            _appointmentQueue.Enqueue(appt);

            return (true, $"Appointment #{appt.AppointmentId} booked for '{patient.Name}' ({department}). Patient added to waiting queue at position #{_appointmentQueue.Count}.", appt);
        }

        /// <summary>
        /// Serves the next patient at the front of the FIFO Queue.
        /// Time Complexity: O(1)
        /// </summary>
        public (bool Success, string Message, Appointment? ServedAppointment) ServeNextAppointment()
        {
            if (_appointmentQueue.IsEmpty)
            {
                return (false, "Appointment Queue is currently empty. No patients waiting to be served.", null);
            }

            Appointment? served = _appointmentQueue.Dequeue();
            if (served == null)
            {
                return (false, "No appointment available.", null);
            }

            served.Status = "Served";

            // Automatically record the completed consultation in the visit history linked list
            AddVisitRecord(served.PatientId, served.PatientName, "Consultant Physician", $"{served.Department} Consultation", "Patient consulted and prescription issued.");

            return (true, $"Now Serving: Patient '{served.PatientName}' (ID: {served.PatientId}) for Appointment #{served.AppointmentId} ({served.Department}).", served);
        }

        /// <summary>
        /// Returns all appointments waiting in the FIFO Queue.
        /// </summary>
        public List<Appointment> GetWaitingAppointments()
        {
            return _appointmentQueue.GetAll();
        }

        // =========================================================================
        // D. VISIT HISTORY (Singly Linked List)
        // =========================================================================

        /// <summary>
        /// Adds a completed visit record to the head of the Singly Linked List.
        /// Time Complexity: O(1)
        /// </summary>
        public VisitRecord AddVisitRecord(int patientId, string patientName, string doctorName, string diagnosis, string dischargeNotes)
        {
            VisitRecord record = new VisitRecord(_nextRecordId++, patientId, patientName, doctorName, diagnosis, dischargeNotes);
            _visitHistory.InsertAtHead(record);
            return record;
        }

        /// <summary>
        /// Traverses the singly linked list and returns all completed visit records.
        /// Time Complexity: O(n)
        /// </summary>
        public List<VisitRecord> GetAllVisitHistory()
        {
            return _visitHistory.GetAll();
        }

        /// <summary>
        /// Searches visit history by Patient ID using linked list traversal.
        /// Time Complexity: O(n)
        /// </summary>
        public List<VisitRecord> SearchVisitHistoryByPatientId(int patientId)
        {
            return _visitHistory.SearchByPatientId(patientId);
        }

        /// <summary>
        /// Deletes a specific visit record by Record ID from the singly linked list.
        /// Time Complexity: O(n)
        /// </summary>
        public (bool Success, string Message) DeleteVisitRecord(int recordId)
        {
            bool deleted = _visitHistory.DeleteByRecordId(recordId);
            if (deleted)
            {
                return (true, $"Visit Record #{recordId} successfully deleted from history.");
            }
            return (false, $"Error: Visit Record #{recordId} was not found in the history.");
        }

        // =========================================================================
        // E. DASHBOARD SUMMARY STATS
        // =========================================================================

        public object GetDashboardStats()
        {
            int totalPatients = _patients.Count;
            int totalBeds = _beds.Length; // 20
            int occupiedBeds = 0;

            for (int i = 0; i < _beds.Length; i++)
            {
                if (_beds[i].IsOccupied)
                {
                    occupiedBeds++;
                }
            }

            int availableBeds = totalBeds - occupiedBeds;
            int waitingAppointments = _appointmentQueue.Count;
            int completedVisits = _visitHistory.Count;

            return new
            {
                TotalPatients = totalPatients,
                TotalBeds = totalBeds,
                AvailableBeds = availableBeds,
                OccupiedBeds = occupiedBeds,
                WaitingAppointments = waitingAppointments,
                CompletedVisits = completedVisits
            };
        }

        // =========================================================================
        // SEED SAMPLE DATA
        // =========================================================================
        private void SeedSampleData()
        {
            // Seed Patients
            _patients.Add(new Patient(101, "Ali Khan", 32, "0300-1234567", "Fever and cold"));
            _patients.Add(new Patient(102, "Sara Ahmed", 26, "0311-2345678", "Routine prenatal checkup"));
            _patients.Add(new Patient(103, "Bilal Tariq", 45, "0322-3456789", "Chest discomfort"));
            _patients.Add(new Patient(104, "Fatima Noor", 19, "0333-4567890", "Sprained left ankle"));
            _patients.Add(new Patient(105, "Zeeshan Malik", 58, "0344-5678901", "Type 2 diabetes follow-up"));

            // Seed Bed allocations (Beds 1, 2, 3 occupied)
            _beds[0].IsOccupied = true;
            _beds[0].AssignedPatientId = 101;
            _beds[0].AssignedPatientName = "Ali Khan";

            _beds[1].IsOccupied = true;
            _beds[1].AssignedPatientId = 103;
            _beds[1].AssignedPatientName = "Bilal Tariq";

            _beds[2].IsOccupied = true;
            _beds[2].AssignedPatientId = 105;
            _beds[2].AssignedPatientName = "Zeeshan Malik";

            // Seed Waiting Appointments (FIFO Queue)
            _appointmentQueue.Enqueue(new Appointment(_nextAppointmentId++, 102, "Sara Ahmed", DateTime.Now.AddMinutes(15), "Obstetrics"));
            _appointmentQueue.Enqueue(new Appointment(_nextAppointmentId++, 104, "Fatima Noor", DateTime.Now.AddMinutes(35), "Orthopedics"));

            // Seed Completed Visit History (Singly Linked List)
            _visitHistory.InsertAtHead(new VisitRecord(_nextRecordId++, 101, "Ali Khan", "Dr. Ayesha", "Viral Flu", "Prescribed paracetamol and rest."));
            _visitHistory.InsertAtHead(new VisitRecord(_nextRecordId++, 103, "Bilal Tariq", "Dr. Farooq", "Hypertension", "ECG normal, blood pressure medication adjusted."));
            _visitHistory.InsertAtHead(new VisitRecord(_nextRecordId++, 104, "Fatima Noor", "Dr. Usman", "Ligament Strain", "Crepe bandage applied, painkillers advised."));
        }
    }
}
