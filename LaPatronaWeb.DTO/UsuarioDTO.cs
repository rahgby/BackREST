using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class UsuarioDTO
    {
        public int IDUsuario { get; set; }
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
        public DateTime FechaRegistro { get; set; }
        public int IdRol { get; set; }
        public string Rol { get; set; }
        public int? IdDia { get; set; }
        public string? Dia { get; set; }
        public int TokenVersion { get; set; }
    }
    public class DiaDescansoDTO
    {
        public int? IdDia { get; set; }
    }
}
