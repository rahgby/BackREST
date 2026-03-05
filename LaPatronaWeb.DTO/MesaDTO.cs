using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class MesaDTO
    {
        public int IDMesa {get; set;}
        public string Nombre {get; set;}
        public bool Estado {get;set;}
        public int? IDUsuario {get;set;}
        public string? Usuario {get;set;}
        public int? IDArea {get;set;}
        public string? Area {get;set;}
        public bool Habilitado {get;set;}
        public bool? Reservado {get;set;}
        public decimal? Total {get;set;}
        public int? IdMesaPadre { get; set; }

        public bool IsMesaUnion { get; set; }
public bool EsDelUsuario { get; set; } = false;
    }
}