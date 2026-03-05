using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class Cliente
    {
        [Key]
        public int IdCliente { get; set; }
        public string? Correo { get; set; }           // CAMBIAR A NULLABLE
        public string? Password { get; set; }         // CAMBIAR A NULLABLE
        public string Nombre { get; set; }
        public string Apellido { get; set; }
        public string TipoDoc { get; set; }
        public string Documento { get; set; }
        public string? Direccion { get; set; }        // CAMBIAR A NULLABLE
        public string? Telefono { get; set; }         // YA ES NULLABLE, BIEN
        public DateTime FechaIngreso { get; set; }
        public DateTime? FechaNacimiento { get; set; } // CAMBIAR A NULLABLE
        public DateTime? FechaEliminado { get; set; }
        public bool Estado {get;set;}
    }
}