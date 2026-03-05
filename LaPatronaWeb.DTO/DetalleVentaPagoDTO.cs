namespace LaPatronaWeb.DTO
{
    public class DetalleVentaPagoDTO
    {

        public int? IdVenta {get;set;}
        public string MetodoPago { get; set; } // "EFECTIVO", "TARJETA", "YAPE"
        public decimal Monto { get; set; }
        public int IdCaja { get; set; }
    }
}