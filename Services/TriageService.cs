using System;
using System.Collections.Generic;
using IPS.Models;

namespace IPS.Services
{
    /// <summary>
    /// Contrato para el servicio de triaje.
    /// </summary>
    public interface ITriageService
    {
        Priority EvaluatePriority(Patient patient);
        int CalculateTriageScore(Patient patient);
    }

    /// <summary>
    /// Servicio de triaje clínico simplificado.
    /// 
    /// ALGORITMO DE PUNTUACIÓN:
    ///   - Síntomas críticos (dolor pecho, dificultad respirar, etc.): +40 pts c/u
    ///   - Síntomas moderados (fiebre alta, vómito, etc.):             +20 pts c/u
    ///   - Síntomas leves:                                              +5  pts c/u
    ///   - Edad extrema (< 5 o > 70 años):                            +15 pts
    /// 
    /// CLASIFICACIÓN:
    ///   >= 40 → Urgente
    ///   >= 20 → Prioritaria
    ///    < 20 → General
    /// </summary>
    public class TriageService : ITriageService
    {
        // Síntomas y sus puntajes de criticidad
        private static readonly Dictionary<string, int> CriticalSymptoms = new(StringComparer.OrdinalIgnoreCase)
        {
            { "dolor de pecho", 40 },
            { "dificultad para respirar", 40 },
            { "pérdida de conciencia", 40 },
            { "convulsiones", 40 },
            { "sangrado intenso", 40 },
            { "trauma craneal", 40 },
        };

        private static readonly Dictionary<string, int> ModerateSymptoms = new(StringComparer.OrdinalIgnoreCase)
        {
            { "fiebre alta", 20 },
            { "vómito frecuente", 20 },
            { "dolor abdominal intenso", 20 },
            { "fractura", 20 },
            { "mareo intenso", 20 },
            { "deshidratacion", 20 },
        };

        /// <summary>
        /// Calcula el puntaje de triaje basado en síntomas y demografía del paciente.
        /// </summary>
        public int CalculateTriageScore(Patient patient)
        {
            if (patient == null) throw new ArgumentNullException(nameof(patient));

            int score = 0;

            // Evaluar síntomas del paciente
            foreach (var symptom in patient.Symptoms)
            {
                if (CriticalSymptoms.TryGetValue(symptom, out int criticalScore))
                    score += criticalScore;
                else if (ModerateSymptoms.TryGetValue(symptom, out int moderateScore))
                    score += moderateScore;
                else
                    score += 5; // Síntoma leve no categorizado
            }

            // Bonus por edad en grupos vulnerables
            if (patient.Age < 5 || patient.Age > 70)
                score += 15;

            return score;
        }

        /// <summary>
        /// Evalúa y asigna la prioridad al paciente según su puntaje de triaje.
        /// Modifica directamente el estado del paciente.
        /// </summary>
        public Priority EvaluatePriority(Patient patient)
        {
            int score = CalculateTriageScore(patient);

            Priority priority = score switch
            {
                >= 40 => Priority.Urgent,
                >= 20 => Priority.Priority,
                _     => Priority.General
            };

            patient.AssignPriority(priority);
            return priority;
        }

        /// <summary>
        /// Retorna la lista de síntomas conocidos para asistir el registro.
        /// </summary>
        public static IEnumerable<string> GetKnownSymptoms()
        {
            var symptoms = new List<string>(CriticalSymptoms.Keys);
            symptoms.AddRange(ModerateSymptoms.Keys);
            return symptoms;
        }
    }
}