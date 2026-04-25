namespace parcial2.Modelos
{
    public class Paciente
    {
        public string IdPaciente { get; set; } = string.Empty; // PAC-2026-XXX
        public string NombrePaciente { get; set; } = string.Empty;
        public int NivelGravedad { get; set; } // 1-5
        public string Estado { get; set; } = "En espera"; // En espera, Atendido, Derivado
        public string CarnetMedico { get; set; } = string.Empty;
        public DateTime FechaIngreso { get; set; }
    }
}
