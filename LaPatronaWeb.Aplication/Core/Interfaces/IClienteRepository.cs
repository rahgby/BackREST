using LaPatronaWeb.DTO;
using LaPatronaWeb.Aplication.Core.Entities;
using System;
using LaPatronaWeb.Aplication.Core.Interfaces; // Para las interfaces
using LaPatronaWeb.Aplication.Infraestructure.Repository; // Para las implementaciones
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
 public interface IClienteRepository
{
    Task<List<ClienteDTO>> getAllList(string pSearch = "");
    Task<List<ClienteDTO>> getList(string pSearch = "");
    Task<List<ClienteDTO>> getInactivosList(string pSearch = "");
    Task<ClienteDTO> getById(int pId);
    Task<ResponseCommonDTO> updateItem(ClienteDTO pItem);
    Task<ResponseCommonDTO> deleteItem(int pId);
    Task<ResponseCommonDTO> saveItem(ClienteDTO pItem);
    Task<ResponseCommonDTO> RecuperarCliente(int pId);
    

}
}