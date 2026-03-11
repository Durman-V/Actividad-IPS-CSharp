using System;
using System.Collections.Generic;
using System.Linq;
using IPS.Models;

namespace IPS.Repositories
{
    /// <summary>
    /// Contrato para el repositorio de pacientes (DIP - Dependency Inversion).
    /// Permite cambiar la implementación sin afectar los servicios.
    /// </summary>
    public interface IPatientRepository
    {
        void Add(Patient patient);
        Patient? GetById(Guid id);
        Patient? GetByDocument(string documentId);
        IReadOnlyList<Patient> GetAll();
        bool Exists(string documentId);
    }

    /// <summary>
    /// Implementación en memoria del repositorio de pacientes.
    /// Almacena pacientes durante la ejecución de la aplicación.
    /// </summary>
    public class InMemoryPatientRepository : IPatientRepository
    {
        private readonly Dictionary<Guid, Patient> _patients = new();

        public void Add(Patient patient)
        {
            if (patient == null) throw new ArgumentNullException(nameof(patient));
            if (_patients.ContainsKey(patient.Id))
                throw new InvalidOperationException($"El paciente con ID {patient.Id} ya existe.");

            _patients[patient.Id] = patient;
        }

        public Patient? GetById(Guid id) =>
            _patients.TryGetValue(id, out var patient) ? patient : null;

        public Patient? GetByDocument(string documentId) =>
            _patients.Values.FirstOrDefault(p =>
                p.DocumentId.Equals(documentId, StringComparison.OrdinalIgnoreCase));

        public IReadOnlyList<Patient> GetAll() =>
            _patients.Values.OrderBy(p => p.RegistrationTime).ToList().AsReadOnly();

        public bool Exists(string documentId) =>
            _patients.Values.Any(p =>
                p.DocumentId.Equals(documentId, StringComparison.OrdinalIgnoreCase));
    }
}