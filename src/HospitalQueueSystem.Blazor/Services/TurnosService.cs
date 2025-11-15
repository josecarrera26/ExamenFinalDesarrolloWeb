using System.Net.Http.Json;
using HospitalQueueSystem.Models;

namespace HospitalQueueSystem.Blazor.Services
{
    public class TurnosService
    {
        private readonly HttpClient _httpClient;
        private readonly AuthService _authService;

        public TurnosService(IHttpClientFactory httpClientFactory, AuthService authService)
        {
            _httpClient = httpClientFactory.CreateClient("HospitalAPI");
            _authService = authService;
            Console.WriteLine("TurnosService inicializado con HttpClient nombrado");
            Console.WriteLine($"BaseAddress: {_httpClient.BaseAddress}");
        }

        public async Task<List<Turno>> GetTurnos()
        {
            try
            {
                await _authService.SetAuthorizationHeader();
                return await _httpClient.GetFromJsonAsync<List<Turno>>("api/turnos") ?? new List<Turno>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting turnos: {ex.Message}");
                return new List<Turno>();
            }
        }

        public async Task<List<Turno>> GetTurnosPorClinica(int clinicaId)
        {
            try
            {
                await _authService.SetAuthorizationHeader();
                return await _httpClient.GetFromJsonAsync<List<Turno>>($"api/turnos/clinica/{clinicaId}") ?? new List<Turno>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting turnos por clinica: {ex.Message}");
                return new List<Turno>();
            }
        }

        public async Task<List<Clinica>> GetClinicas()
        {
            try
            {
                await _authService.SetAuthorizationHeader();
                return await _httpClient.GetFromJsonAsync<List<Clinica>>("api/clinicas") ?? new List<Clinica>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting clinicas: {ex.Message}");
                return new List<Clinica>();
            }
        }

        public async Task<Turno?> CrearTurno(Turno turno)
        {
            try
            {
                await _authService.SetAuthorizationHeader();
                var response = await _httpClient.PostAsJsonAsync("api/turnos", turno);
                return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<Turno>() : null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating turno: {ex.Message}");
                return null;
            }
        }

        public async Task<bool> LlamarTurno(int turnoId)
        {
            try
            {
                await _authService.SetAuthorizationHeader();
                var response = await _httpClient.PostAsync($"api/turnos/{turnoId}/llamar", null);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error llamando turno: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> AtenderTurno(int turnoId)
        {
            try
            {
                await _authService.SetAuthorizationHeader();
                var response = await _httpClient.PostAsync($"api/turnos/{turnoId}/atender", null);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error atendiendo turno: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> CompletarTurno(int turnoId)
        {
            try
            {
                await _authService.SetAuthorizationHeader();
                var response = await _httpClient.PostAsync($"api/turnos/{turnoId}/completar", null);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error completando turno: {ex.Message}");
                return false;
            }
        }

        // NUEVOS MÉTODOS PARA REASIGNACIÓN
        public async Task<bool> ReasignarTurno(ReasignacionRequest request)
        {
            try
            {
                await _authService.SetAuthorizationHeader();
                var response = await _httpClient.PostAsJsonAsync("api/turnos/reasignar", request);

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("Turno reasignado exitosamente");
                    return true;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Error reasignando turno: {response.StatusCode} - {errorContent}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception reasignando turno: {ex.Message}");
                return false;
            }
        }

        public async Task<List<ReasignacionTurno>> GetHistorialReasignaciones(int turnoId)
        {
            try
            {
                await _authService.SetAuthorizationHeader();
                return await _httpClient.GetFromJsonAsync<List<ReasignacionTurno>>($"api/turnos/{turnoId}/reasignaciones")
                       ?? new List<ReasignacionTurno>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error obteniendo historial de reasignaciones: {ex.Message}");
                return new List<ReasignacionTurno>();
            }
        }

        // Métodos async con sufijo Async para compatibilidad
        public async Task<List<Turno>?> GetTurnosAsync()
        {
            return await GetTurnos();
        }

        public async Task<List<Turno>?> GetTurnosPorClinicaAsync(int clinicaId)
        {
            return await GetTurnosPorClinica(clinicaId);
        }

        public async Task<List<Clinica>?> GetClinicasAsync()
        {
            return await GetClinicas();
        }

        public async Task<Turno?> CrearTurnoAsync(Turno turno)
        {
            return await CrearTurno(turno);
        }

        public async Task<bool> LlamarTurnoAsync(int turnoId)
        {
            return await LlamarTurno(turnoId);
        }
    }
}