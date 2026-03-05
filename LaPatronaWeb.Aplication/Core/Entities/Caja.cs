using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class Caja
    {
        [Key]
        public int IdCaja { get; set; }
        public DateTime? FechaCierre{ get; set; }
        public decimal? Monto { get; set; }
        public DateTime? FechaInicio{ get; set; }
        public bool? Estado {get;set;}
        public decimal? MontoInicial {get;set;}
        public decimal? MontoPropina {get;set;}
        public decimal? VentaNeta {get;set;}
        public decimal? MontoYape {get;set;}
        public decimal? MontoEfectivo {get;set;}
        public decimal? MontoTarjeta {get;set;}

        public decimal? MontoPlin { get; set; }
    }
}