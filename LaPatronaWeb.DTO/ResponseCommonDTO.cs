using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class ResponseCommonDTO
    {
        public bool success { get; set; }
        public string message { get; set; }

         public object? data { get; set; } // Aquí puedes enviar cualquier información adicional
    }
}
