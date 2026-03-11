using IPS.Export;
using IPS.Repositories;
using IPS.Services;
using IPS.UI;

/// <summary>
/// Punto de entrada de la aplicación IPS.
/// 
/// COMPOSICIÓN DE DEPENDENCIAS (Poor Man's DI):
/// Aquí se instancian y conectan todos los componentes del sistema.
/// En un proyecto real se usaría un contenedor DI como Microsoft.Extensions.DependencyInjection.
/// </summary>
class Program
{
    static void Main(string[] args)
    {
        // ─── Composición de dependencias ──────────────────────────────────

        // Repositorio: almacenamiento en memoria durante la sesión
        var patientRepository = new InMemoryPatientRepository();

        // Servicios de negocio
        var triageService = new TriageService();
        var turnManager = new TurnManager();
        var simulator = new AttentionSimulator(turnManager);
        var reportService = new ReportService(patientRepository, turnManager);

        // Exportación
        var jsonExporter = new JsonExporter(patientRepository, turnManager);

        // Interfaz de usuario
        var menu = new ConsoleMenu(
            patientRepository,
            triageService,
            turnManager,
            simulator,
            reportService,
            jsonExporter
        );

        // ─── Cargar datos de demo (opcional) ──────────────────────────────
        // Descomenta la siguiente línea para pre-cargar pacientes de prueba:
        // SeedDemoData(patientRepository, triageService, turnManager);

        // ─── Iniciar aplicación ───────────────────────────────────────────
        menu.Run();
    }

    /// <summary>
    /// Carga datos de prueba para demostración del sistema.
    /// Útil para desarrollo y testing manual.
    /// </summary>
    static void SeedDemoData(
        IPatientRepository repo,
        ITriageService triage,
        ITurnManager turnManager)
    {
        var demoPatients = new[]
        {
            ("María García",   45, IPS.Models.Gender.Female, "CC-001", new[] { "dolor de pecho", "dificultad para respirar" }),
            ("Carlos Pérez",   32, IPS.Models.Gender.Male,   "CC-002", new[] { "fiebre alta", "vómito frecuente" }),
            ("Ana Rodríguez",  67, IPS.Models.Gender.Female, "CC-003", new[] { "mareo intenso" }),
            ("Luis Martínez",   8, IPS.Models.Gender.Male,   "CC-004", new[] { "tos", "malestar general" }),
            ("Sofía López",    28, IPS.Models.Gender.Female, "CC-005", new[] { "convulsiones" }),
        };

        foreach (var (name, age, gender, doc, symptoms) in demoPatients)
        {
            var patient = new IPS.Models.Patient(name, age, gender, doc);
            patient.Symptoms.AddRange(symptoms);
            triage.EvaluatePriority(patient);
            repo.Add(patient);
            turnManager.AssignTurn(patient);
        }
    }
}