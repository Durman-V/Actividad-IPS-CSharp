using System;
using System.Collections.Generic;
using System.Linq;
using IPS.Models;

namespace IPS.Services
{
    /// <summary>
    /// Contrato para el gestor de turnos.
    /// </summary>
    public interface ITurnManager
    {
        Turn AssignTurn(Patient patient);
        IReadOnlyList<Turn> GetPendingTurns();
        IReadOnlyList<Turn> GetAllTurns();
        Turn? GetNextTurn();
    }

    /// <summary>
    /// Gestiona la cola de turnos con atención por prioridad.
    /// 
    /// ORDEN DE ATENCIÓN:
    ///   1. Urgente  (Priority = 1)
    ///   2. Prioritaria (Priority = 2)
    ///   3. General  (Priority = 3)
    ///   Dentro del mismo nivel: FIFO (orden de llegada)
    /// </summary>
    public class TurnManager : ITurnManager
    {
        private readonly List<Turn> _allTurns = new();
        private int _turnCounter = 1;

        /// <summary>
        /// Asigna un número de turno al paciente y lo ingresa a la cola.
        /// </summary>
        public Turn AssignTurn(Patient patient)
        {
            if (patient == null) throw new ArgumentNullException(nameof(patient));

            var turn = new Turn(_turnCounter++, patient);
            _allTurns.Add(turn);
            return turn;
        }

        /// <summary>
        /// Obtiene los turnos en espera ordenados por prioridad y llegada.
        /// </summary>
        public IReadOnlyList<Turn> GetPendingTurns() =>
            _allTurns
                .Where(t => t.Status == AttentionStatus.Waiting)
                .OrderBy(t => (int)t.Priority)
                .ThenBy(t => t.AssignedAt)
                .ToList()
                .AsReadOnly();

        /// <summary>
        /// Retorna el siguiente turno a atender (mayor prioridad + más antiguo).
        /// </summary>
        public Turn? GetNextTurn() =>
            GetPendingTurns().FirstOrDefault();

        public IReadOnlyList<Turn> GetAllTurns() =>
            _allTurns.AsReadOnly();
    }
}