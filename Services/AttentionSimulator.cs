using System;
using System.Threading;
using IPS.Models;

namespace IPS.Services
{
    /// <summary>
    /// Contrato para el simulador de atención médica.
    /// </summary>
    public interface IAttentionSimulator
    {
        Turn? AttendNextPatient();
        bool HasPendingPatients();
    }

    /// <summary>
    /// Simula el proceso de atención médica de pacientes en cola.
    /// Respeta el orden de prioridad definido por el triaje.
    /// 
    /// Tiempos simulados por prioridad (para demostración):
    ///   Urgente:     500ms  (simula atención inmediata)
    ///   Prioritaria: 300ms
    ///   General:     200ms
    /// </summary>
    public class AttentionSimulator : IAttentionSimulator
    {
        private readonly ITurnManager _turnManager;

        public AttentionSimulator(ITurnManager turnManager)
        {
            _turnManager = turnManager ?? throw new ArgumentNullException(nameof(turnManager));
        }

        /// <summary>
        /// Atiende al siguiente paciente en la cola respetando la prioridad.
        /// Retorna el turno atendido o null si no hay pacientes en espera.
        /// </summary>
        public Turn? AttendNextPatient()
        {
            var nextTurn = _turnManager.GetNextTurn();
            if (nextTurn == null) return null;

            // Iniciar la atención
            nextTurn.StartAttention();

            // Simular tiempo de atención según prioridad
            int simulatedDurationMs = GetSimulatedDurationMs(nextTurn.Priority);
            Thread.Sleep(simulatedDurationMs);

            // Completar la atención
            nextTurn.CompleteAttention();

            return nextTurn;
        }

        public bool HasPendingPatients() =>
            _turnManager.GetNextTurn() != null;

        /// <summary>
        /// Define el tiempo simulado de atención según el nivel de prioridad.
        /// </summary>
        private static int GetSimulatedDurationMs(Priority priority) => priority switch
        {
            Priority.Urgent   => 500,
            Priority.Priority => 300,
            Priority.General  => 200,
            _ => 200
        };
    }
}