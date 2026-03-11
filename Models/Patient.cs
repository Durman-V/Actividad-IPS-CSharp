using System;
using System.Collections.Generic;

namespace IPS.Models
{
    /// <summary>
    /// Representa un paciente registrado en el sistema de la IPS.
    /// Contiene información demográfica, síntomas y prioridad asignada.
    /// </summary>
    public class Patient
    {
        // ─── Identificación ────────────────────────────────────────────────
        public Guid Id { get; }
        public string FullName { get; set; }
        public int Age { get; set; }
        public Gender Gender { get; set; }
        public string DocumentId { get; set; }

        // ─── Clínico ───────────────────────────────────────────────────────
        public List<string> Symptoms { get; set; }
        public Priority AssignedPriority { get; private set; }
        public DateTime RegistrationTime { get; }

        // ─── Constructor ───────────────────────────────────────────────────
        public Patient(string fullName, int age, Gender gender, string documentId)
        {
            Id = Guid.NewGuid();
            FullName = fullName ?? throw new ArgumentNullException(nameof(fullName));
            Age = age;
            Gender = gender;
            DocumentId = documentId ?? throw new ArgumentNullException(nameof(documentId));
            Symptoms = new List<string>();
            AssignedPriority = Priority.General;
            RegistrationTime = DateTime.Now;
        }

        /// <summary>
        /// Asigna la prioridad determinada por el triaje.
        /// </summary>
        public void AssignPriority(Priority priority)
        {
            AssignedPriority = priority;
        }

        public override string ToString() =>
            $"[{DocumentId}] {FullName} | Edad: {Age} | Prioridad: {AssignedPriority}";
    }
}