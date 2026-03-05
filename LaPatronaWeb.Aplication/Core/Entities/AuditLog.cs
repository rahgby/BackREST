using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    [Table("logs_auditoria")]
    public class AuditLog
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("fecha_hora")]
        public DateTime FechaHora { get; set; }

        [Column("usuario_id")]
        public int UsuarioId { get; set; }

        [Column("accion")]
        public string Accion { get; set; }

        [Column("entidad")]
        public string Entidad { get; set; }

        [Column("entidad_id")]
        public int EntidadId { get; set; }

        [Column("datos_anteriores")]
        public string? DatosAnteriores { get; set; } // El ? permite nulls

        [Column("datos_nuevos")]
        public string? DatosNuevos { get; set; }

        [Column("ip_origen")]
        public string IpOrigen { get; set; }

        [Column("usuario_nombre")]
        public string? UsuarioNombre { get; set; }
    }
}