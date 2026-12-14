using System;

namespace HospitalManagementSystem
{
    /// <summary>
    /// Represents a patient registered in the hospital system.
    /// Stores basic demographics and contact details.
    /// </summary>
    public class Patient
    {
        public int PatientId { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; }
        public string Contact { get; set; } = string.Empty;
        public string BasicVisitDetails { get; set; } = string.Empty;
        public DateTime RegisteredAt { get; set; } = DateTime.Now;

        public Patient() { }

        public Patient(int id, string name, int age, string contact, string details)
        {
            PatientId = id;
            Name = name;
            Age = age;
            Contact = contact;
            BasicVisitDetails = details;
            RegisteredAt = DateTime.Now;
        }
    }

    /// <summary>
    /// Represents a single hospital bed from the fixed 20-bed array.
    /// Uses 1-based BedNumber (1 to 20).
    /// </summary>
    public class Bed
    {
        public int BedNumber { get; set; }
        public bool IsOccupied { get; set; }
        public int? AssignedPatientId { get; set; }
        public string? AssignedPatientName { get; set; }

        public Bed() { }

        public Bed(int bedNumber)
        {
            BedNumber = bedNumber;
            IsOccupied = false;
            AssignedPatientId = null;
            AssignedPatientName = null;
        }
    }

    /// <summary>
    /// Represents an appointment booked for a patient.
    /// Handled in a FIFO Queue (First In, First Out).
    /// </summary>
    public class Appointment
    {
        public int AppointmentId { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public DateTime AppointmentTime { get; set; }
        public string Department { get; set; } = string.Empty;
        public string Status { get; set; } = "Waiting"; // "Waiting", "Served"

        public Appointment() { }

        public Appointment(int appointmentId, int patientId, string patientName, DateTime appointmentTime, string department)
        {
            AppointmentId = appointmentId;
            PatientId = patientId;
            PatientName = patientName;
            AppointmentTime = appointmentTime;
            Department = department;
            Status = "Waiting";
        }
    }

    /// <summary>
    /// Represents a completed patient visit or discharge record.
    /// Stored dynamically in a Singly Linked List (VisitHistory).
    /// </summary>
    public class VisitRecord
    {
        public int RecordId { get; set; }
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public string Diagnosis { get; set; } = string.Empty;
        public DateTime VisitDate { get; set; } = DateTime.Now;
        public string DischargeNotes { get; set; } = string.Empty;

        public VisitRecord() { }

        public VisitRecord(int recordId, int patientId, string patientName, string doctorName, string diagnosis, string dischargeNotes)
        {
            RecordId = recordId;
            PatientId = patientId;
            PatientName = patientName;
            DoctorName = doctorName;
            Diagnosis = diagnosis;
            VisitDate = DateTime.Now;
            DischargeNotes = dischargeNotes;
        }
    }
}
