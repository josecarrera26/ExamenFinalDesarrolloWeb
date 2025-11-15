using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HospitalQueueSystem.Models
{
    public class ReasignacionTurno
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int TurnoId { get; set; }

        [Required]
        public int ClinicaAnteriorId { get; set; }

        [Required]
        public int ClinicaNuevaId { get; set; }

        [Required]
        [StringLength(500)]
        public string Motivo { get; set; } = string.Empty;

        [Required]
        public DateTime FechaReasignacion { get; set; } = DateTime.UtcNow;

        // Navegación
        [ForeignKey("TurnoId")]
        public Turno? Turno { get; set; }

        [ForeignKey("ClinicaAnteriorId")]
        public Clinica? ClinicaAnterior { get; set; }

        [ForeignKey("ClinicaNuevaId")]
        public Clinica? ClinicaNueva { get; set; }
    }
}