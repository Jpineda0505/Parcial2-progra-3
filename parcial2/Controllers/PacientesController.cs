using Microsoft.AspNetCore.Mvc;
using parcial2.Modelos;
using Microsoft.EntityFrameworkCore;

namespace parcial2.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PacientesController : ControllerBase
    {
        private readonly AppDbContext _context;
        
        // Lista oficial de carnets de médicos válidos
        private static readonly List<string> CarnetsMedicosValidos = new()
        {
            "MED-1010",
            "MED-2020",
            "MED-3030",
            "MED-4040",
            "MED-5050"
        };

        public PacientesController(AppDbContext context)
        {
            _context = context;
        }

        // POST: api/pacientes
        [HttpPost]
        public async Task<ActionResult<PacienteResponseDto>> CrearPaciente([FromBody] CrearPacienteDto dto)
        {
            // 1. Validación de Autorización: Carnet del médico debe existir
            if (!CarnetsMedicosValidos.Contains(dto.CarnetMedico))
            {
                return Unauthorized(new { mensaje = "Carnet del médico no autorizado" });
            }

            // 2. Validación de Nivel de Gravedad (1-5)
            if (dto.NivelGravedad < 1 || dto.NivelGravedad > 5)
            {
                return BadRequest(new { mensaje = "El nivel de gravedad debe estar entre 1 y 5" });
            }

            // 3. Validación de Capacidad Crítica: Si gravedad es 5, verificar max 5 pacientes críticos en espera
            if (dto.NivelGravedad == 5)
            {
                int pacientesCriticosEnEspera = await _context.Pacientes
                    .Where(p => p.NivelGravedad == 5 && p.Estado == "En espera")
                    .CountAsync();

                if (pacientesCriticosEnEspera >= 5)
                {
                    return BadRequest(new { mensaje = "Capacidad máxima alcanzada. Redirección inmediata a otro hospital sugerida" });
                }
            }

            // 4. Generar ID de Paciente: PAC-2026-XXX
            string nuevoIdPaciente = GenerarIdPaciente();

            // 5. Crear el paciente
            var paciente = new Paciente
            {
                IdPaciente = nuevoIdPaciente,
                NombrePaciente = dto.NombrePaciente,
                NivelGravedad = dto.NivelGravedad,
                Estado = "En espera",
                CarnetMedico = dto.CarnetMedico,
                FechaIngreso = DateTime.UtcNow
            };

            _context.Pacientes.Add(paciente);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(ObtenerPaciente), new { id = paciente.IdPaciente },
                new PacienteResponseDto(paciente));
        }

        // GET: api/pacientes (con algoritmo de ordenamiento manual)
        [HttpGet]
        public async Task<ActionResult<List<PacienteResponseDto>>> ObtenerPacientes()
        {
            // Obtener todos los pacientes desde la BD (sin ORDER BY)
            var pacientes = await _context.Pacientes.ToListAsync();

            // Aplicar algoritmo de Burbuja para ordenarlos
            OrdenarPacientesPorBurbuja(pacientes);

            // Convertir a DTOs y retornar
            var resultado = pacientes.Select(p => new PacienteResponseDto(p)).ToList();
            return Ok(resultado);
        }

        // GET: api/pacientes/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<PacienteResponseDto>> ObtenerPaciente(string id)
        {
            var paciente = await _context.Pacientes.FindAsync(id);

            if (paciente == null)
            {
                return NotFound(new { mensaje = "Paciente no encontrado" });
            }

            return Ok(new PacienteResponseDto(paciente));
        }

        // PUT: api/pacientes/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> ActualizarPaciente(string id, [FromBody] ActualizarPacienteDto dto)
        {
            var paciente = await _context.Pacientes.FindAsync(id);

            if (paciente == null)
            {
                return NotFound(new { mensaje = "Paciente no encontrado" });
            }

            // Validar carnet si se proporciona
            if (!string.IsNullOrEmpty(dto.CarnetMedico) && !CarnetsMedicosValidos.Contains(dto.CarnetMedico))
            {
                return Unauthorized(new { mensaje = "Carnet del médico no autorizado" });
            }

            // Validar estado
            var estadosValidos = new[] { "En espera", "Atendido", "Derivado" };
            if (!string.IsNullOrEmpty(dto.Estado) && !estadosValidos.Contains(dto.Estado))
            {
                return BadRequest(new { mensaje = "El estado debe ser: En espera, Atendido o Derivado" });
            }

            // Validar nivel de gravedad
            if (dto.NivelGravedad.HasValue && (dto.NivelGravedad < 1 || dto.NivelGravedad > 5))
            {
                return BadRequest(new { mensaje = "El nivel de gravedad debe estar entre 1 y 5" });
            }

            // Actualizar campos
            if (!string.IsNullOrEmpty(dto.NombrePaciente))
                paciente.NombrePaciente = dto.NombrePaciente;
            
            if (dto.NivelGravedad.HasValue)
                paciente.NivelGravedad = dto.NivelGravedad.Value;
            
            if (!string.IsNullOrEmpty(dto.Estado))
                paciente.Estado = dto.Estado;
            
            if (!string.IsNullOrEmpty(dto.CarnetMedico))
                paciente.CarnetMedico = dto.CarnetMedico;

            _context.Pacientes.Update(paciente);
            await _context.SaveChangesAsync();

            return Ok(new PacienteResponseDto(paciente));
        }

        // DELETE: api/pacientes/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> EliminarPaciente(string id)
        {
            var paciente = await _context.Pacientes.FindAsync(id);

            if (paciente == null)
            {
                return NotFound(new { mensaje = "Paciente no encontrado" });
            }

            _context.Pacientes.Remove(paciente);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // ==================== MÉTODOS PRIVADOS ====================

        /// <summary>
        /// Genera un nuevo ID de Paciente con formato PAC-2026-XXX
        /// </summary>
        private string GenerarIdPaciente()
        {
            var ultimoPaciente = _context.Pacientes
                .AsEnumerable()
                .OrderByDescending(p => p.IdPaciente)
                .FirstOrDefault();

            int correlativo = 1;

            if (ultimoPaciente != null)
            {
                // Extraer el correlativo del último ID (PAC-2026-XXX)
                if (ultimoPaciente.IdPaciente.Split('-').Length == 3)
                {
                    if (int.TryParse(ultimoPaciente.IdPaciente.Split('-')[2], out int ultimoCorrelativo))
                    {
                        correlativo = ultimoCorrelativo + 1;
                    }
                }
            }

            return $"PAC-2026-{correlativo:D3}";
        }

        /// <summary>
        /// Algoritmo de Burbuja para ordenar pacientes:
        /// 1. Primero por Gravedad (descendente: 5, 4, 3, 2, 1)
        /// 2. A igual gravedad, por FechaIngreso (ascendente: más antiguo primero)
        /// </summary>
        private void OrdenarPacientesPorBurbuja(List<Paciente> pacientes)
        {
            int n = pacientes.Count;

            for (int i = 0; i < n - 1; i++)
            {
                for (int j = 0; j < n - i - 1; j++)
                {
                    // Comparar dos pacientes consecutivos
                    bool debeintercambiar = false;

                    if (pacientes[j].NivelGravedad < pacientes[j + 1].NivelGravedad)
                    {
                        // El paciente j tiene menor gravedad, debe ir después
                        debeintercambiar = true;
                    }
                    else if (pacientes[j].NivelGravedad == pacientes[j + 1].NivelGravedad)
                    {
                        // Mismo nivel de gravedad, comparar por fecha (más antiguo primero)
                        if (pacientes[j].FechaIngreso > pacientes[j + 1].FechaIngreso)
                        {
                            debeintercambiar = true;
                        }
                    }

                    // Intercambiar si es necesario
                    if (debeintercambiar)
                    {
                        var temp = pacientes[j];
                        pacientes[j] = pacientes[j + 1];
                        pacientes[j + 1] = temp;
                    }
                }
            }
        }
    }

    // DTOs para solicitudes y respuestas
    public class CrearPacienteDto
    {
        public string NombrePaciente { get; set; } = string.Empty;
        public int NivelGravedad { get; set; }
        public string CarnetMedico { get; set; } = string.Empty;
    }

    public class ActualizarPacienteDto
    {
        public string? NombrePaciente { get; set; }
        public int? NivelGravedad { get; set; }
        public string? Estado { get; set; }
        public string? CarnetMedico { get; set; }
    }

    public class PacienteResponseDto
    {
        public string IdPaciente { get; set; }
        public string NombrePaciente { get; set; }
        public int NivelGravedad { get; set; }
        public string Estado { get; set; }
        public string CarnetMedico { get; set; }
        public DateTime FechaIngreso { get; set; }

        public PacienteResponseDto(Paciente paciente)
        {
            IdPaciente = paciente.IdPaciente;
            NombrePaciente = paciente.NombrePaciente;
            NivelGravedad = paciente.NivelGravedad;
            Estado = paciente.Estado;
            CarnetMedico = paciente.CarnetMedico;
            FechaIngreso = paciente.FechaIngreso;
        }
    }
}
