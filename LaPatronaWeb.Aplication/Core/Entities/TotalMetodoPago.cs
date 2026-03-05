namespace LaPatronaWeb.Aplication.Core.Entities
{

public class TotalPorMetodoDTO
    {
        public string MetodoPago { get; set; } // "YAPE", "EFECTIVO", etc.
        public decimal Total { get; set; }     // La suma del dinero
        public int CantidadTransacciones { get; set; } // Opcional: cuántas veces se usó
    }

}