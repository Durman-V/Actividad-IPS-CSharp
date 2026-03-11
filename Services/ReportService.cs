using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using IPS.Models;
using IPS.Repositories;

namespace IPS.Services
{
    /// <summary>
    /// Resumen estadístico del sistema de atención.
    /// </summary>
    public record AttentionReport(
        int TotalPatients,
        int TotalAttended,
        int TotalPending,
        Dictionary<Priority, int> PatientsByPriority,
        Dictionary<Priority, int> AttendedByPriority,
        double? AverageWaitingTimeMinutes,
        double? AverageAttentionTimeMinutes,
        List<string> MostFrequentSymptoms,
        DateTime GeneratedAt
    );

    /// <summary>
    /// Contrato para el servicio de reportes y métricas.
    /// </summary>
    public interface IReportService
    {
        AttentionReport GenerateReport();
        string FormatReportAsText(AttentionReport report);
    }

    /// <summary>
    /// Servicio que genera métricas y reportes del sistema de atención de la IPS.
    /// Cumple con SRP: su única responsabilidad es el cálculo y formato de reportes.
    /// </summary>
    public class ReportService : IReportService
    {
        private readonly IPatientRepository _patientRepository;
        private readonly ITurnManager _turnManager;

        public ReportService(IPatientRepository patientRepository, ITurnManager turnManager)
        {
            _patientRepository = patientRepository ?? throw new ArgumentNullException(nameof(patientRepository));
            _turnManager = turnManager ?? throw new ArgumentNullException(nameof(turnManager));
        }

        /// <summary>
        /// Genera un reporte completo con métricas del sistema.
        /// </summary>
        public AttentionReport GenerateReport()
        {
            var allPatients = _patientRepository.GetAll();
            var allTurns = _turnManager.GetAllTurns();
            var completedTurns = allTurns.Where(t => t.Status == AttentionStatus.Completed).ToList();
            var pendingTurns = allTurns.Where(t => t.Status == AttentionStatus.Waiting).ToList();

            // Distribución por prioridad
            var patientsByPriority = CountByPriority(allPatients.Select(p => p.AssignedPriority));
            var attendedByPriority = CountByPriority(completedTurns.Select(t => t.Priority));

            // Tiempos promedio
            double? avgWaiting = completedTurns.Any()
                ? completedTurns.Average(t => t.WaitingTimeMinutes ?? 0)
                : null;

            double? avgAttention = completedTurns.Any()
                ? completedTurns.Average(t => t.AttentionTimeMinutes ?? 0)
                : null;

            // Síntomas más frecuentes (top 5)
            var topSymptoms = allPatients
                .SelectMany(p => p.Symptoms)
                .GroupBy(s => s, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .Take(5)
                .Select(g => $"{g.Key} ({g.Count()})")
                .ToList();

            return new AttentionReport(
                TotalPatients: allPatients.Count,
                TotalAttended: completedTurns.Count,
                TotalPending: pendingTurns.Count,
                PatientsByPriority: patientsByPriority,
                AttendedByPriority: attendedByPriority,
                AverageWaitingTimeMinutes: avgWaiting,
                AverageAttentionTimeMinutes: avgAttention,
                MostFrequentSymptoms: topSymptoms,
                GeneratedAt: DateTime.Now
            );
        }

        /// <summary>
        /// Formatea el reporte como texto legible para consola.
        /// </summary>
        public string FormatReportAsText(AttentionReport report)
        {
            var sb = new StringBuilder();
            string separator = new string('═', 50);

            sb.AppendLine(separator);
            sb.AppendLine("         REPORTE DE ATENCIÓN - IPS SISTEMA");
            sb.AppendLine(separator);
            sb.AppendLine($"  Generado: {report.GeneratedAt:dd/MM/yyyy HH:mm:ss}");
            sb.AppendLine(separator);

            sb.AppendLine("\n  📊 RESUMEN GENERAL");
            sb.AppendLine($"  Total pacientes registrados : {report.TotalPatients}");
            sb.AppendLine($"  Pacientes atendidos         : {report.TotalAttended}");
            sb.AppendLine($"  Pacientes en espera         : {report.TotalPending}");

            sb.AppendLine("\n  🏥 DISTRIBUCIÓN POR PRIORIDAD (Registrados)");
            foreach (var kvp in report.PatientsByPriority.OrderBy(k => (int)k.Key))
                sb.AppendLine($"  {GetPriorityIcon(kvp.Key)} {kvp.Key,-15}: {kvp.Value}");

            sb.AppendLine("\n  ✅ ATENDIDOS POR PRIORIDAD");
            foreach (var kvp in report.AttendedByPriority.OrderBy(k => (int)k.Key))
                sb.AppendLine($"  {GetPriorityIcon(kvp.Key)} {kvp.Key,-15}: {kvp.Value}");

            sb.AppendLine("\n  ⏱  TIEMPOS PROMEDIO");
            sb.AppendLine($"  Espera   : {FormatTime(report.AverageWaitingTimeMinutes)}");
            sb.AppendLine($"  Atención : {FormatTime(report.AverageAttentionTimeMinutes)}");

            if (report.MostFrequentSymptoms.Any())
            {
                sb.AppendLine("\n  🩺 SÍNTOMAS MÁS FRECUENTES");
                foreach (var symptom in report.MostFrequentSymptoms)
                    sb.AppendLine($"  • {symptom}");
            }

            sb.AppendLine(separator);
            return sb.ToString();
        }

        // ─── Helpers ──────────────────────────────────────────────────────────

        private static Dictionary<Priority, int> CountByPriority(IEnumerable<Priority> priorities)
        {
            var result = new Dictionary<Priority, int>
            {
                [Priority.Urgent]   = 0,
                [Priority.Priority] = 0,
                [Priority.General]  = 0
            };

            foreach (var p in priorities)
                result[p]++;

            return result;
        }

        private static string GetPriorityIcon(Priority priority) => priority switch
        {
            Priority.Urgent   => "🔴",
            Priority.Priority => "🟡",
            Priority.General  => "🟢",
            _ => "⚪"
        };

        private static string FormatTime(double? minutes)
        {
            if (!minutes.HasValue) return "Sin datos";
            if (minutes.Value < 1) return $"{minutes.Value * 60:F0} segundos";
            return $"{minutes.Value:F2} minutos";
        }
    }
}