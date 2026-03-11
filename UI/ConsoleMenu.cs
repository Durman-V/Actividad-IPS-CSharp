using System;
using System.Collections.Generic;
using System.Linq;
using IPS.Export;
using IPS.Models;
using IPS.Repositories;
using IPS.Services;

namespace IPS.UI
{
    /// <summary>
    /// Interfaz de usuario de consola para el sistema de la IPS.
    /// Principio SRP: esta clase solo gestiona la presentación e interacción con el usuario.
    /// Toda la lógica de negocio está delegada en los servicios.
    /// </summary>
    public class ConsoleMenu
    {
        // ─── Dependencias (inyectadas por constructor) ─────────────────────
        private readonly IPatientRepository _patientRepository;
        private readonly ITriageService _triageService;
        private readonly ITurnManager _turnManager;
        private readonly IAttentionSimulator _simulator;
        private readonly IReportService _reportService;
        private readonly JsonExporter _jsonExporter;

        private bool _isRunning = true;

        public ConsoleMenu(
            IPatientRepository patientRepository,
            ITriageService triageService,
            ITurnManager turnManager,
            IAttentionSimulator simulator,
            IReportService reportService,
            JsonExporter jsonExporter)
        {
            _patientRepository = patientRepository;
            _triageService = triageService;
            _turnManager = turnManager;
            _simulator = simulator;
            _reportService = reportService;
            _jsonExporter = jsonExporter;
        }

        /// <summary>
        /// Punto de entrada principal del menú. Ejecuta el ciclo de la aplicación.
        /// </summary>
        public void Run()
        {
            ShowWelcome();

            while (_isRunning)
            {
                ShowMainMenu();
                string option = ReadInput("Seleccione una opción").Trim();
                ProcessMenuOption(option);
            }
        }

        // ─── Menú principal ────────────────────────────────────────────────

        private void ShowMainMenu()
        {
            Console.WriteLine();
            PrintSeparator();
            Console.WriteLine("  MENÚ PRINCIPAL");
            PrintSeparator();
            Console.WriteLine("  1. Registrar nuevo paciente");
            Console.WriteLine("  2. Ver cola de turnos");
            Console.WriteLine("  3. Atender siguiente paciente");
            Console.WriteLine("  4. Simular atención completa (todos)");
            Console.WriteLine("  5. Ver listado de pacientes");
            Console.WriteLine("  6. Generar reporte de métricas");
            Console.WriteLine("  7. Exportar datos a JSON");
            Console.WriteLine("  0. Salir");
            PrintSeparator();
        }

        private void ProcessMenuOption(string option)
        {
            Console.WriteLine();
            switch (option)
            {
                case "1": RegisterPatient(); break;
                case "2": ShowTurnQueue(); break;
                case "3": AttendNextPatient(); break;
                case "4": SimulateFullAttention(); break;
                case "5": ShowPatientList(); break;
                case "6": ShowReport(); break;
                case "7": ExportToJson(); break;
                case "0": ExitApplication(); break;
                default:
                    PrintWarning("Opción no válida. Intente nuevamente.");
                    break;
            }
        }

        // ─── Opción 1: Registrar paciente ──────────────────────────────────

        private void RegisterPatient()
        {
            PrintHeader("REGISTRAR NUEVO PACIENTE");

            try
            {
                // Datos básicos
                string fullName = ReadRequiredInput("Nombre completo");
                int age = ReadIntInput("Edad", min: 0, max: 120);
                string documentId = ReadRequiredInput("Número de documento");

                // Verificar duplicado
                if (_patientRepository.Exists(documentId))
                {
                    PrintWarning($"Ya existe un paciente con el documento '{documentId}'.");
                    return;
                }

                Gender gender = ReadGender();

                // Crear paciente
                var patient = new Patient(fullName, age, gender, documentId);

                // Registrar síntomas
                RegisterSymptoms(patient);

                // Ejecutar triaje
                Priority priority = _triageService.EvaluatePriority(patient);
                int score = _triageService.CalculateTriageScore(patient);

                // Guardar paciente
                _patientRepository.Add(patient);

                // Asignar turno
                Turn turn = _turnManager.AssignTurn(patient);

                // Mostrar resultado
                Console.WriteLine();
                PrintSuccess("✅ PACIENTE REGISTRADO EXITOSAMENTE");
                Console.WriteLine($"  Nombre    : {patient.FullName}");
                Console.WriteLine($"  Documento : {patient.DocumentId}");
                Console.WriteLine($"  Puntaje triaje: {score} pts");
                Console.WriteLine($"  Prioridad : {GetPriorityDisplay(priority)}");
                Console.WriteLine($"  Turno     : #{turn.TurnNumber:D3}");
            }
            catch (Exception ex)
            {
                PrintError($"Error al registrar paciente: {ex.Message}");
            }
        }

        private void RegisterSymptoms(Patient patient)
        {
            Console.WriteLine("\n  Síntomas conocidos:");
            var knownSymptoms = TriageService.GetKnownSymptoms().ToList();

            for (int i = 0; i < knownSymptoms.Count; i++)
                Console.WriteLine($"  {i + 1,2}. {knownSymptoms[i]}");

            Console.WriteLine("  (También puede escribir síntomas personalizados)");
            Console.WriteLine("  Ingrese síntomas separados por coma. Ej: 3, fiebre alta, tos");
            Console.WriteLine("  O presione Enter para omitir:");

            string input = Console.ReadLine()?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(input)) return;

            foreach (var part in input.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string symptomInput = part.Trim();

                // Si es un número, tomar el síntoma de la lista
                if (int.TryParse(symptomInput, out int index) && index >= 1 && index <= knownSymptoms.Count)
                    patient.Symptoms.Add(knownSymptoms[index - 1]);
                else if (!string.IsNullOrWhiteSpace(symptomInput))
                    patient.Symptoms.Add(symptomInput);
            }
        }

        // ─── Opción 2: Cola de turnos ──────────────────────────────────────

        private void ShowTurnQueue()
        {
            PrintHeader("COLA DE TURNOS PENDIENTES");

            var pendingTurns = _turnManager.GetPendingTurns();

            if (!pendingTurns.Any())
            {
                PrintInfo("No hay pacientes en espera.");
                return;
            }

            Console.WriteLine($"  {"#Turno",-8} {"Paciente",-25} {"Prioridad",-15} {"Llegada",-20}");
            PrintSeparator('-');

            foreach (var turn in pendingTurns)
            {
                string priorityDisplay = GetPriorityLabel(turn.Priority);
                Console.WriteLine($"  #{turn.TurnNumber:D3,-6} {turn.Patient.FullName,-25} {priorityDisplay,-15} {turn.AssignedAt:HH:mm:ss}");
            }

            Console.WriteLine($"\n  Total en espera: {pendingTurns.Count}");
        }

        // ─── Opción 3: Atender siguiente ───────────────────────────────────

        private void AttendNextPatient()
        {
            PrintHeader("ATENDER SIGUIENTE PACIENTE");

            if (!_simulator.HasPendingPatients())
            {
                PrintInfo("No hay pacientes en cola de espera.");
                return;
            }

            var nextTurn = _turnManager.GetNextTurn();
            if (nextTurn == null) return;

            Console.WriteLine($"  Llamando turno #{nextTurn.TurnNumber:D3}: {nextTurn.Patient.FullName}");
            Console.WriteLine($"  Prioridad: {GetPriorityDisplay(nextTurn.Priority)}");
            Console.Write("  Atendiendo");

            // Simular con puntos de progreso
            Turn? attendedTurn = null;
            var progressThread = new System.Threading.Thread(() =>
            {
                for (int i = 0; i < 3; i++)
                {
                    System.Threading.Thread.Sleep(150);
                    Console.Write(".");
                }
                attendedTurn = _simulator.AttendNextPatient();
            });
            progressThread.Start();
            progressThread.Join();

            Console.WriteLine(" ✓");

            if (attendedTurn != null)
            {
                PrintSuccess($"\n  ✅ Paciente atendido: {attendedTurn.Patient.FullName}");
                Console.WriteLine($"  Tiempo de atención: {FormatTime(attendedTurn.AttentionTimeMinutes)}");
            }
        }

        // ─── Opción 4: Simular atención completa ───────────────────────────

        private void SimulateFullAttention()
        {
            PrintHeader("SIMULACIÓN DE ATENCIÓN COMPLETA");

            if (!_simulator.HasPendingPatients())
            {
                PrintInfo("No hay pacientes en cola de espera.");
                return;
            }

            int attended = 0;
            Console.WriteLine("  Iniciando simulación...\n");

            while (_simulator.HasPendingPatients())
            {
                var turn = _simulator.AttendNextPatient();
                if (turn != null)
                {
                    attended++;
                    Console.WriteLine($"  ✓ #{turn.TurnNumber:D3} {turn.Patient.FullName,-25} [{GetPriorityLabel(turn.Priority)}]");
                }
            }

            Console.WriteLine();
            PrintSuccess($"Simulación completa. {attended} paciente(s) atendido(s).");
        }

        // ─── Opción 5: Listado de pacientes ────────────────────────────────

        private void ShowPatientList()
        {
            PrintHeader("LISTADO DE PACIENTES REGISTRADOS");

            var patients = _patientRepository.GetAll();

            if (!patients.Any())
            {
                PrintInfo("No hay pacientes registrados.");
                return;
            }

            foreach (var patient in patients)
            {
                Console.WriteLine($"  {GetPriorityLabel(patient.AssignedPriority)} {patient}");
                if (patient.Symptoms.Any())
                    Console.WriteLine($"       Síntomas: {string.Join(", ", patient.Symptoms)}");
                Console.WriteLine();
            }
        }

        // ─── Opción 6: Reporte ─────────────────────────────────────────────

        private void ShowReport()
        {
            var report = _reportService.GenerateReport();
            string formatted = _reportService.FormatReportAsText(report);
            Console.WriteLine(formatted);
        }

        // ─── Opción 7: Exportar JSON ───────────────────────────────────────

        private void ExportToJson()
        {
            PrintHeader("EXPORTAR DATOS A JSON");

            string defaultPath = $"ips_datos_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            Console.WriteLine($"  Ruta sugerida: {defaultPath}");
            Console.Write("  Ingrese ruta (Enter para usar la sugerida): ");
            string input = Console.ReadLine()?.Trim() ?? string.Empty;

            string filePath = string.IsNullOrWhiteSpace(input) ? defaultPath : input;

            try
            {
                string savedPath = _jsonExporter.ExportToJson(filePath);
                PrintSuccess($"✅ Datos exportados correctamente a:\n  {System.IO.Path.GetFullPath(savedPath)}");
            }
            catch (Exception ex)
            {
                PrintError($"Error al exportar: {ex.Message}");
            }
        }

        // ─── Opción 0: Salir ───────────────────────────────────────────────

        private void ExitApplication()
        {
            Console.WriteLine("\n  ¡Hasta luego! Sistema IPS cerrado correctamente.");
            _isRunning = false;
        }

        // ─── Helpers de entrada ────────────────────────────────────────────

        private static string ReadInput(string prompt)
        {
            Console.Write($"  {prompt}: ");
            return Console.ReadLine() ?? string.Empty;
        }

        private static string ReadRequiredInput(string prompt)
        {
            while (true)
            {
                Console.Write($"  {prompt}: ");
                string value = Console.ReadLine()?.Trim() ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(value)) return value;

                PrintWarning($"  '{prompt}' no puede estar vacío. Intente de nuevo.");
            }
        }

        private static int ReadIntInput(string prompt, int min = int.MinValue, int max = int.MaxValue)
        {
            while (true)
            {
                Console.Write($"  {prompt} ({min}-{max}): ");
                string input = Console.ReadLine()?.Trim() ?? string.Empty;

                if (int.TryParse(input, out int value) && value >= min && value <= max)
                    return value;

                PrintWarning($"  Por favor ingrese un número entero entre {min} y {max}.");
            }
        }

        private static Gender ReadGender()
        {
            Console.WriteLine("  Género: 1. Masculino  2. Femenino  3. Otro");
            while (true)
            {
                Console.Write("  Seleccione (1/2/3): ");
                string input = Console.ReadLine()?.Trim() ?? string.Empty;

                return input switch
                {
                    "1" => Gender.Male,
                    "2" => Gender.Female,
                    "3" => Gender.Other,
                    _ => (Gender)(-1)
                } is Gender g && Enum.IsDefined(typeof(Gender), g)
                    ? g
                    : ReadGender();
            }
        }

        // ─── Helpers visuales ──────────────────────────────────────────────

        private static void ShowWelcome()
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine(@"
  ╔══════════════════════════════════════════════════╗
  ║        SISTEMA DE GESTIÓN DE ATENCIÓN IPS        ║
  ║         Triaje · Turnos · Métricas · Export      ║
  ╚══════════════════════════════════════════════════╝");
            Console.ResetColor();
        }

        private static void PrintHeader(string title)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            PrintSeparator();
            Console.WriteLine($"  {title}");
            PrintSeparator();
            Console.ResetColor();
        }

        private static void PrintSeparator(char ch = '═') =>
            Console.WriteLine(new string(ch, 52));

        private static void PrintSuccess(string msg)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  {msg}");
            Console.ResetColor();
        }

        private static void PrintWarning(string msg)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  ⚠  {msg}");
            Console.ResetColor();
        }

        private static void PrintError(string msg)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  ❌ {msg}");
            Console.ResetColor();
        }

        private static void PrintInfo(string msg)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"  ℹ  {msg}");
            Console.ResetColor();
        }

        private static string GetPriorityDisplay(Priority priority) => priority switch
        {
            Priority.Urgent   => "🔴 URGENTE",
            Priority.Priority => "🟡 PRIORITARIA",
            Priority.General  => "🟢 GENERAL",
            _ => "⚪ DESCONOCIDA"
        };

        private static string GetPriorityLabel(Priority priority) => priority switch
        {
            Priority.Urgent   => "[🔴 URG]",
            Priority.Priority => "[🟡 PRI]",
            Priority.General  => "[🟢 GEN]",
            _ => "[⚪ ---]"
        };

        private static string FormatTime(double? minutes)
        {
            if (!minutes.HasValue) return "N/A";
            if (minutes.Value < 1) return $"{minutes.Value * 60:F0}s";
            return $"{minutes.Value:F2} min";
        }
    }
}