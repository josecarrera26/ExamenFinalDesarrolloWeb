using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HospitalQueueSystem.Models;
using HospitalQueueSystem.Models.Data;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace HospitalQueueSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TurnosController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TurnosController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Turno>>> GetTurnos()
        {
            return await _context.Turnos
                .Include(t => t.Paciente)
                .Include(t => t.Clinica)
                .Include(t => t.Medico)
                .ToListAsync();
        }

        [HttpGet("clinica/{clinicaId}")]
        public async Task<ActionResult<IEnumerable<Turno>>> GetTurnosPorClinica(int clinicaId)
        {
            return await _context.Turnos
                .Include(t => t.Paciente)
                .Include(t => t.Clinica)
                .Where(t => t.ClinicaId == clinicaId &&
                           (t.Estado == "Pendiente" || t.Estado == "Llamado" || t.Estado == "EnAtencion"))
                .OrderBy(t => t.NumeroTurno)
                .ToListAsync();
        }

        [HttpGet("display")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<object>>> GetTurnosDisplay()
        {
            var turnos = await _context.Turnos
                .Include(t => t.Paciente)
                .Include(t => t.Clinica)
                .Where(t => t.Estado == "Llamado" || t.Estado == "EnAtencion")
                .Select(t => new
                {
                    ClinicaNombre = t.Clinica.Nombre,
                    t.NumeroTurno,
                    PacienteNombre = t.Paciente.Nombre,
                    t.Estado
                })
                .ToListAsync();

            return Ok(turnos);
        }

        [HttpPost]
        public async Task<ActionResult<Turno>> PostTurno(Turno turno)
        {
            // Obtener el último número de turno para esta clínica
            var ultimoTurno = await _context.Turnos
                .Where(t => t.ClinicaId == turno.ClinicaId)
                .OrderByDescending(t => t.NumeroTurno)
                .FirstOrDefaultAsync();

            turno.NumeroTurno = ultimoTurno?.NumeroTurno + 1 ?? 1;
            turno.Estado = "Pendiente";
            turno.FechaCreacion = DateTime.UtcNow;

            _context.Turnos.Add(turno);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetTurno", new { id = turno.Id }, turno);
        }

        [HttpPost("{id}/llamar")]
        [Authorize(Roles = "Medico,Enfermero")]
        public async Task<IActionResult> LlamarTurno(int id)
        {
            var turno = await _context.Turnos.FindAsync(id);
            if (turno == null) return NotFound();

            turno.Estado = "Llamado";
            turno.FechaLlamado = DateTime.UtcNow;

            var medicoId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(medicoId, out int idMedico))
                turno.MedicoId = idMedico;

            await _context.SaveChangesAsync();
            return Ok(turno);
        }

        [HttpPost("{id}/atender")]
        [Authorize(Roles = "Medico")]
        public async Task<IActionResult> AtenderTurno(int id)
        {
            var turno = await _context.Turnos.FindAsync(id);
            if (turno == null) return NotFound();

            turno.Estado = "EnAtencion";
            turno.FechaAtencion = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return Ok(turno);
        }

        [HttpPost("{id}/completar")]
        [Authorize(Roles = "Medico")]
        public async Task<IActionResult> CompletarTurno(int id)
        {
            var turno = await _context.Turnos.FindAsync(id);
            if (turno == null) return NotFound();

            turno.Estado = "Atendido";
            await _context.SaveChangesAsync();

            return Ok(turno);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Turno>> GetTurno(int id)
        {
            var turno = await _context.Turnos
                .Include(t => t.Paciente)
                .Include(t => t.Clinica)
                .Include(t => t.Medico)
                .FirstOrDefaultAsync(t => t.Id == id);

            return turno == null ? NotFound() : turno;
        }

        // NUEVO MÉTODO PARA REASIGNACIÓN DE TURNOS
        [HttpPost("reasignar")]
        [Authorize(Roles = "Recepcion,Medico,Enfermero")]
        public async Task<IActionResult> ReasignarTurno([FromBody] ReasignacionRequest request)
        {
            try
            {
                // Buscar el turno
                var turno = await _context.Turnos
                    .Include(t => t.Clinica)
                    .FirstOrDefaultAsync(t => t.Id == request.TurnoId);

                if (turno == null)
                {
                    return NotFound(new { message = "Turno no encontrado" });
                }

                // Verificar que la nueva clínica existe y está activa
                var nuevaClinica = await _context.Clinicas
                    .FirstOrDefaultAsync(c => c.Id == request.NuevaClinicaId && c.Activa);

                if (nuevaClinica == null)
                {
                    return BadRequest(new { message = "Clínica destino no válida o inactiva" });
                }

                // Verificar que no se está intentando reasignar a la misma clínica
                if (turno.ClinicaId == request.NuevaClinicaId)
                {
                    return BadRequest(new { message = "El turno ya está asignado a esta clínica" });
                }

                // Guardar la clínica anterior
                var clinicaAnteriorId = turno.ClinicaId;

                // Obtener el último número de turno para la nueva clínica
                var ultimoTurnoNuevaClinica = await _context.Turnos
                    .Where(t => t.ClinicaId == request.NuevaClinicaId)
                    .OrderByDescending(t => t.NumeroTurno)
                    .FirstOrDefaultAsync();

                var nuevoNumeroTurno = ultimoTurnoNuevaClinica?.NumeroTurno + 1 ?? 1;

                // Actualizar el turno con la nueva clínica y número de turno
                turno.ClinicaId = request.NuevaClinicaId;
                turno.NumeroTurno = nuevoNumeroTurno;

                // Registrar la reasignación en el historial
                var reasignacion = new ReasignacionTurno
                {
                    TurnoId = request.TurnoId,
                    ClinicaAnteriorId = clinicaAnteriorId,
                    ClinicaNuevaId = request.NuevaClinicaId,
                    Motivo = request.Motivo,
                    FechaReasignacion = DateTime.UtcNow
                };

                _context.ReasignacionesTurnos.Add(reasignacion);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Turno reasignado exitosamente",
                    turnoId = turno.Id,
                    clinicaAnterior = clinicaAnteriorId,
                    clinicaNueva = request.NuevaClinicaId,
                    nuevoNumeroTurno = nuevoNumeroTurno
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error al reasignar turno: {ex.Message}" });
            }
        }

        // NUEVO MÉTODO PARA OBTENER EL HISTORIAL DE REASIGNACIONES
        [HttpGet("{id}/reasignaciones")]
        public async Task<IActionResult> GetHistorialReasignaciones(int id)
        {
            try
            {
                // Verificar que el turno existe
                var turnoExiste = await _context.Turnos.AnyAsync(t => t.Id == id);
                if (!turnoExiste)
                {
                    return NotFound(new { message = "Turno no encontrado" });
                }

                var reasignaciones = await _context.ReasignacionesTurnos
                    .Include(r => r.ClinicaAnterior)
                    .Include(r => r.ClinicaNueva)
                    .Where(r => r.TurnoId == id)
                    .OrderByDescending(r => r.FechaReasignacion)
                    .Select(r => new
                    {
                        r.Id,
                        r.TurnoId,
                        ClinicaAnterior = r.ClinicaAnterior.Nombre,
                        ClinicaNueva = r.ClinicaNueva.Nombre,
                        r.Motivo,
                        FechaReasignacion = r.FechaReasignacion
                    })
                    .ToListAsync();

                return Ok(reasignaciones);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error al obtener historial de reasignaciones: {ex.Message}" });
            }
        }

        // NUEVO MÉTODO PARA OBTENER REASIGNACIONES RECIENTES (OPCIONAL)
        [HttpGet("reasignaciones/recientes")]
        [Authorize(Roles = "Recepcion,Medico,Enfermero")]
        public async Task<IActionResult> GetReasignacionesRecientes()
        {
            try
            {
                var reasignacionesRecientes = await _context.ReasignacionesTurnos
                    .Include(r => r.Turno)
                    .ThenInclude(t => t.Paciente)
                    .Include(r => r.ClinicaAnterior)
                    .Include(r => r.ClinicaNueva)
                    .Where(r => r.FechaReasignacion >= DateTime.UtcNow.AddDays(-7)) // Últimos 7 días
                    .OrderByDescending(r => r.FechaReasignacion)
                    .Take(50) // Últimas 50 reasignaciones
                    .Select(r => new
                    {
                        r.Id,
                        TurnoId = r.TurnoId,
                        Paciente = r.Turno.Paciente.Nombre,
                        IdentificacionPaciente = r.Turno.Paciente.Identificacion,
                        ClinicaAnterior = r.ClinicaAnterior.Nombre,
                        ClinicaNueva = r.ClinicaNueva.Nombre,
                        r.Motivo,
                        FechaReasignacion = r.FechaReasignacion
                    })
                    .ToListAsync();

                return Ok(reasignacionesRecientes);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error al obtener reasignaciones recientes: {ex.Message}" });
            }
        }
    }
}