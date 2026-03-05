using System.Collections.Concurrent;
using System.Text;

namespace LaPatrona.API.Servces
{
    public class SseService
    {
        // las conexiones activas: ID de usuario -> (HttpResponse, rol)
        private readonly ConcurrentDictionary<string, (HttpResponse response, string rol)> _connections = new();

        // 👉 Registrar una conexión junto con el rol
        public void RegisterConnection(string idUsuario, string rol, HttpResponse response)
        {
            _connections[idUsuario] = (response, rol);
            Console.WriteLine($"📡 [SSE-REGISTRO] Usuario {idUsuario} registrado con rol: {rol}");
            Console.WriteLine($"📊 [SSE-REGISTRO] Conexiones activas: {_connections.Count}");
        }

        public void RemoveConnection(string idUsuario)
        {
            _connections.TryRemove(idUsuario, out _);
            Console.WriteLine($"🚪 [SSE] Usuario {idUsuario} desconectado");
        }



        public async Task SendEventAsync(string idUsuario, string eventData)
        {
            if (_connections.TryGetValue(idUsuario, out var data))
            {
                try
                {
                    var formattedData = $"data: {eventData}\n\n";
                    var bytes = Encoding.UTF8.GetBytes(formattedData);

                    Console.WriteLine($"📤 [SSE] Enviando evento a usuario {idUsuario} (Rol: {data.rol}): {eventData}");

                    await data.response.Body.WriteAsync(bytes);
                    await data.response.Body.FlushAsync();

                    Console.WriteLine($"✅ [SSE] Evento enviado correctamente a usuario {idUsuario}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ [SSE] Error al enviar evento a usuario {idUsuario}: {ex.Message}");
                    RemoveConnection(idUsuario);
                }
            }
            else
            {
                Console.WriteLine($"⚠️ [SSE] No se encontró conexión activa para usuario {idUsuario}");
            }
        }

        public async Task
        SendToAllAsync(string eventData)
        {
            foreach (var kvp in _connections)
            {
                await SendEventAsync(kvp.Key, eventData);
            }
        }

        public async Task NotificarAperturaCajaAsync(object cajaData)
        {
            Console.WriteLine("💰 [SSE-CAJA] Notificando apertura de caja a todos los usuarios");

            var eventData = System.Text.Json.JsonSerializer.Serialize(new
            {
                tipo = "CAJA_ABIERTA",
                mensaje = "Se ha abierto una nueva caja",
                caja = cajaData,
                timestamp = DateTime.Now
            });

            await SendToAllAsync(eventData);
            Console.WriteLine($"✅ [SSE-CAJA] Notificación de apertura enviada a {_connections.Count} usuarios");
        }

        // 👉 NUEVO: Notificar sobre cierre de caja
        public async Task NotificarCierreCajaAsync(object cajaData)
        {
            Console.WriteLine("💰 [SSE-CAJA] Notificando cierre de caja a todos los usuarios");

            var eventData = System.Text.Json.JsonSerializer.Serialize(new
            {
                tipo = "CAJA_CERRADA",
                mensaje = "Se ha cerrado la caja actual",
                caja = cajaData,
                timestamp = DateTime.Now
            });

            await SendToAllAsync(eventData);
            Console.WriteLine($"✅ [SSE-CAJA] Notificación de cierre enviada a {_connections.Count} usuarios");
        }

        // 👉 SOLO Caja
        public async Task SendToCajaAsync(string eventData)
        {
            Console.WriteLine($"👔 [SSE-ADMINS] Buscando caja conectada");
            int contador = 0;
            foreach (var kvp in _connections)
            {
                string idUsuario = kvp.Key;
                var (response, rol) = kvp.Value;

                if (rol == "Caja")
                {
                    Console.WriteLine($"   👤 [SSE-ADMINS] Enviando a caja {idUsuario}");
                    await SendEventAsync(idUsuario, eventData);
                    contador++;
                }
            }
            Console.WriteLine($"✅ [SSE-CAJA] Total Caja notificados: {contador}");
        }


        

        // 👉 SOLO Cocteleros
       
        // 👉 SOLO Postres
        
        public async Task SendToUniqueRolesAsync(IEnumerable<string> rolesInteresados, string eventData, string? excluirIdUsuario = null)
        {
            // 1. Limpiamos el ID del autor para que la comparación sea infalible
            string? authorId = excluirIdUsuario?.Trim();

            var destinatariosUnicos = new HashSet<string>();

            foreach (var kvp in _connections)
            {
                string currentUserId = kvp.Key.Trim();
                var (response, rol) = kvp.Value;

                // REGLA DE ORO: 
                // Si el rol está en la lista de interesados 
                // Y el ID no es el del autor que hizo la acción...
                if (rolesInteresados.Contains(rol) && currentUserId != authorId)
                {
                    destinatariosUnicos.Add(currentUserId);
                }
            }

            foreach (var idUsuario in destinatariosUnicos)
            {
                await SendEventAsync(idUsuario, eventData);
            }
        }

        // 👉 NUEVO: Todos los roles de cocina (Cocteles + Postres)
        

        // 👉 NUEVO: Todos los roles importantes (Administradores + Cocteles + Postres)
       

        public async Task SendToUserAndAdminsAsync(string idUsuario, string eventData)
        {
            // Enviar al usuario destinatario
            await SendEventAsync(idUsuario, eventData);

            // Enviar a todos los administradores (menos al usuario si también es admin, opcional)
            foreach (var kvp in _connections)
            {
                var (response, rol) = kvp.Value;
                if (rol == "Administrador" && kvp.Key != idUsuario)
                {
                    await SendEventAsync(kvp.Key, eventData);
                }
            }
        }
    }
}