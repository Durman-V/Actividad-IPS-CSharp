using System;

namespace IPS.Models
{
    /// <summary>
    /// Representa el turno asignado a un paciente dentro del sistema de atención.
    /// Registra tiempos y estado del proceso de atención.
    /// </summary>
    public class Turn
    {
        public int TurnNumber { get; }
        public Patient Patient { get; }
        public Priority Priority { get; }
        public AttentionStatus Status { get; private set; }
        public DateTime AssignedAt { get; }
        public DateTime? AttendedAt { get; private set; }
        public DateTime? CompletedAt { get; private set; }

        /// <summary>
        /// Tiempo de espera en minutos (desde asignación hasta atención).
        /// </summary>
        public double? WaitingTimeMinutes =>
            AttendedAt.HasValue ? (AttendedAt.Value - AssignedAt).TotalMinutes : null;

        /// <summary>
        /// Tiempo de atención en minutos (desde atención hasta completado).
        /// </summary>
        public double? AttentionTimeMinutes =>
            CompletedAt.HasValue && AttendedAt.HasValue
                ? (CompletedAt.Value - AttendedAt.Value).TotalMinutes
                : null;

        public Turn(int turnNumber, Patient patient)
        {
            TurnNumber = turnNumber;
            Patient = patient ?? throw new ArgumentNullException(nameof(patient));
            Priority = patient.AssignedPriority;
            Status = AttentionStatus.Waiting;
            AssignedAt = DateTime.Now;
        }

        /// <summary>Marca el turno como en atención.</summary>
        public void StartAttention()
        {
            Status = AttentionStatus.InProgress;
            AttendedAt = DateTime.Now;
        }

        /// <summary>Marca el turno como completado.</summary>
        public void CompleteAttention()
        {
            Status = AttentionStatus.Completed;
            CompletedAt = DateTime.Now;
        }

        public override string ToString() =>
            $"Turno #{TurnNumber:D3} | {Patient.FullName} | {Priority} | Estado: {Status}";
    }
}