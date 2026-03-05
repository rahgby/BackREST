using LaPatronaWeb.Aplication.Core.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Infraestructure.Data
{
    public class ConfigContext : DbContext
    {
        public ConfigContext(DbContextOptions<ConfigContext> options) : base(options)
        {

        }
        public DbSet<Rol> ROL { get; set; }
        public DbSet<Usuario> USUARIO { get; set; }
        public DbSet<Suministro> SUMINISTRO { get; set; }
        public DbSet<Propinas> PROPINAS { get; set; }
        public DbSet<Plato> PLATO { get; set; }
        public DbSet<Dia> DIA { get; set; }
        public DbSet<Area> AREA { get; set; }
        public DbSet<Cliente> CLIENTE { get; set; }
        public DbSet<HistorialSueldos> HISTORIALSUELDOS { get; set; }
        public DbSet<CategoriaSuministro> CATEGORIASUMINISTRO { get; set; }
        public DbSet<CategoriaPlato> CATEGORIAPLATO { get; set; }
        public DbSet<Sabores> SABORES { get; set; }
        public DbSet<Adicional> ADICIONAL { get; set; }
        public DbSet<DetallePlatoAdicional> DETALLEPLATOADICIONAL { get; set; }

        public DbSet<Pedido> PEDIDO { get; set; }
        public DbSet<DetallePedido> DETALLEPEDIDO { get; set; }
        public DbSet<DetallePedidoAdicional> DETALLEPEDIDOADICIONAL { get; set; }
        public DbSet<Promocion> PROMOCION { get; set; }

         public DbSet<Caja> CAJA {get;set;}
         public DbSet<Venta> VENTA {get;set;}
         public DbSet<Mesa> MESA {get;set;}

         public DbSet<UsuarioAreaDetalle> UsuarioAreaDetalle  {get;set;}

         public DbSet<DetalleVentaPago> DETALLEVENTAPAGO {get;set;}

         public DbSet<DetalleVentaPedido> DETALLEVENTAPEDIDO {get;set;}

         public DbSet<AuditLog> AUDITLOG {get;set;}


    }
}
