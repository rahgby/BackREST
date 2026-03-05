using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class AreaDTO
    {
        public int IDArea{ get; set; }
        public string Nombre { get; set; }
        public bool Activo { get; set; }

        public List<UsuarioAreaDetalleDTO>? UsuariosArea { get; set; }

    }
}