using System.ComponentModel.DataAnnotations;


namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class Usuario
    {
        [Key]
        public int IdUsuario { get; set; }
        public bool Estado { get; set; }
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string Codigo { get; set; }
        public string Password { get; set; }
        public string TipoDoc { get; set; }
        public string Documento { get; set; }
        public string Correo { get; set; }
        public string Telefono { get; set; }
        public decimal? Sueldo { get; set; }
        public DateTime? FechaEliminado { get; set; }
        public DateTime FechaIngreso { get; set; }
        public int IdRol { get; set; }
        public int? IdDia { get; set; }
public int TokenVersion { get; set; }
     
    }
}
