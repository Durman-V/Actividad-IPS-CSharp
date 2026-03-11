using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Linq;
using IPS.Models;
using IPS.Repositories;
using IPS.Services;

namespace IPS.Export
{
    /// <summary>
    /// DTO de exportación de paciente (evita exponer el modelo de dominio directamente).
    /// </summary>
    public class PatientExportDto
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public int Age { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string DocumentId { get; set; } = string.Empty;
        public List<string> Symptoms { get; set; } = new();
        public string AssignedPriority { get; set; } = string.Empty;
        public string RegistrationTime { get; set; } = string.Empty;
    }

    /// <summary>
    /// DTO de exportación de turno.
    /// </summary>
    public class TurnExportDto
    {
        public int TurnNumber { get; set; }
        public string PatientDocument { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string AssignedAt { get; set; } = string.Empty;
        public double? WaitingTimeMinutes { get; set; }
        public double? AttentionTimeMinutes { get; set; }
    }

    /// <summary>
    /// Estructura raíz del archivo JSON exportado.
    /// </summary>
    public class IpsExportData
    {
        public string ExportedAt { get; set; } = string.Empty;
        public int TotalPatients { get; set; }
        public List<PatientExportDto> Patients { get; set; } = new();
        public List<TurnExportDto> Turns { get; set; } = new();
    }

    /// <summary>
    /// Exporta los datos del sistema a formato JSON.
    /// Sigue OCP: se puede extender sin modificar la lógica existente.
    /// </summary>
    public class JsonExporter
    {
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly IPatientRepository _patientRepository;
        private readonly ITurnManager _turnManager;

        public JsonExporter(IPatientRepository patientRepository, ITurnManager turnManager)
        {
            _patientRepository = patientRepository ?? throw new ArgumentNullException(nameof(patientRepository));
            _turnManager = turnManager ?? throw new ArgumentNullException(nameof(turnManager));
        }

        /// <summary>
        /// Exporta todos los pacientes y turnos al archivo especificado.
        /// Lanza IOException si no se puede escribir el archivo.
        /// </summary>
        public string ExportToJson(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("La ruta del archivo no puede estar vacía.", nameof(filePath));

            var exportData = BuildExportData();
            string json = JsonSerializer.Serialize(exportData, SerializerOptions);

            File.WriteAllText(filePath, json);
            return filePath;
        }

        private IpsExportData BuildExportData()
        {
            var patients = _patientRepository.GetAll();
            var turns = _turnManager.GetAllTurns();

            return new IpsExportData
            {
                ExportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                TotalPatients = patients.Count,
                Patients = patients.Select(MapPatient).ToList(),
                Turns = turns.Select(MapTurn).ToList()
            };
        }

        private static PatientExportDto MapPatient(Patient p) => new()
        {
            Id = p.Id.ToString(),
            FullName = p.FullName,
            Age = p.Age,
            Gender = p.Gender.ToString(),
            DocumentId = p.DocumentId,
            Symptoms = new List<string>(p.Symptoms),
            AssignedPriority = p.AssignedPriority.ToString(),
            RegistrationTime = p.RegistrationTime.ToString("yyyy-MM-dd HH:mm:ss")
        };

        private static TurnExportDto MapTurn(Turn t) => new()
        {
            TurnNumber = t.TurnNumber,
            PatientDocument = t.Patient.DocumentId,
            PatientName = t.Patient.FullName,
            Priority = t.Priority.ToString(),
            Status = t.Status.ToString(),
            AssignedAt = t.AssignedAt.ToString("yyyy-MM-dd HH:mm:ss"),
            WaitingTimeMinutes = t.WaitingTimeMinutes,
            AttentionTimeMinutes = t.AttentionTimeMinutes
        };
    }
}