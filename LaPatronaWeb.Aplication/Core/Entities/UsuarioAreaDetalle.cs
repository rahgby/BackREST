using System;
using System.ComponentModel.DataAnnotations;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class UsuarioAreaDetalle
    {
        [Key]
        public int IdUsuarioAreaDetalle { get; set; }

        public int IdUsuario { get; set; }

        public int IdArea { get; set; }

        public DateTime FechaAsignacion { get; set; }
    }
}