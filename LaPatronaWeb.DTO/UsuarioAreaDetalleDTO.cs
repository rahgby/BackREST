using System;

namespace LaPatronaWeb.DTO
{
    public class UsuarioAreaDetalleDTO
    {
        public int IDUsuarioAreaDetalle { get; set; }
        public int IDUsuario { get; set; }
        public String? Nombre {get;set;}
        public int IDArea { get; set; }
        public DateTime FechaAsignacion { get; set; }
    }
}
