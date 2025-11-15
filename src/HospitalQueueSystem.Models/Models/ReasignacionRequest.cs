using System.ComponentModel.DataAnnotations;

namespace HospitalQueueSystem.Models
{
    public class ReasignacionRequest
    {
        [Required]
        public int TurnoId { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una clínica válida")]
        public int NuevaClinicaId { get; set; }

        [Required]
        [StringLength(500, MinimumLength = 5, ErrorMessage = "El motivo debe tener entre 5 y 500 caracteres")]
        public string Motivo { get; set; } = string.Empty;
    }
}