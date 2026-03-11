namespace IPS.Models
{
    /// <summary>
    /// Nivel de prioridad asignado por triaje.
    /// Urgente > Prioritaria > General
    /// </summary>
    public enum Priority
    {
        Urgent = 1,
        Priority = 2,
        General = 3
    }

    /// <summary>
    /// Estado de atención del turno del paciente.
    /// </summary>
    public enum AttentionStatus
    {
        Waiting,
        InProgress,
        Completed
    }

    /// <summary>
    /// Género biológico del paciente (relevante para triaje clínico).
    /// </summary>
    public enum Gender
    {
        Male,
        Female,
        Other
    }
}