using System.Net.Http.Json;
using System.Net.Http.Headers;
using Microsoft.JSInterop;
using HospitalQueueSystem.Models;

namespace HospitalQueueSystem.Blazor.Services
{
    public class AuthService
    {
        private readonly HttpClient _httpClient;
        private readonly IJSRuntime _jsRuntime;

        public AuthService(IHttpClientFactory httpClientFactory, IJSRuntime jsRuntime)
        {
            _httpClient = httpClientFactory.CreateClient("HospitalAPI");
            _jsRuntime = jsRuntime;
            Console.WriteLine("AuthService inicializado con HttpClient nombrado");
            Console.WriteLine($"BaseAddress: {_httpClient.BaseAddress}");
        }

        public async Task<LoginResponse?> LoginAsync(LoginRequest request)
        {
            try
            {
                Console.WriteLine("=== INICIANDO PETICION LOGIN ===");
                Console.WriteLine($"Email: {request.Email}");
                Console.WriteLine($"URL destino: {_httpClient.BaseAddress}api/auth/login");
                Console.WriteLine($"Hora: {DateTime.Now:HH:mm:ss}");

                var jsonContent = System.Text.Json.JsonSerializer.Serialize(request);
                Console.WriteLine($"Body Request JSON: {jsonContent}");

                var response = await _httpClient.PostAsJsonAsync("api/auth/login", request);

                Console.WriteLine($"Response Status: {(int)response.StatusCode} {response.StatusCode}");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                    Console.WriteLine("LOGIN EXITOSO");
                    Console.WriteLine($"Usuario: {result?.Nombre}");
                    Console.WriteLine($"Rol: {result?.Rol}");
                    Console.WriteLine($"Token: {result?.Token?.Substring(0, 20)}...");

                    // Guardar token en localStorage usando JSInterop
                    if (!string.IsNullOrEmpty(result?.Token))
                    {
                        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "authToken", result.Token);
                        SetAuthToken(result.Token);
                    }

                    return result;
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"ERROR DEL SERVIDOR: {errorContent}");
                    Console.WriteLine($"Status Code: {response.StatusCode}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"EXCEPCION EN AuthService:");
                Console.WriteLine($"Mensaje: {ex.Message}");
                Console.WriteLine($"Tipo: {ex.GetType().Name}");

                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
                }
                return null;
            }
            finally
            {
                Console.WriteLine("=== FIN PETICION LOGIN ===\n");
            }
        }

        public void SetAuthToken(string token)
        {
            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
                Console.WriteLine("Token configurado en HttpClient");
            }
        }

        public async Task SetAuthorizationHeader()
        {
            try
            {
                var token = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "authToken");
                if (!string.IsNullOrEmpty(token))
                {
                    _httpClient.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Bearer", token);
                    Console.WriteLine("Authorization header configurado desde localStorage");
                }
                else
                {
                    _httpClient.DefaultRequestHeaders.Authorization = null;
                    Console.WriteLine("No se encontro token en localStorage, authorization header removido");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error setting authorization header: {ex.Message}");
            }
        }

        public async Task<string?> GetToken()
        {
            try
            {
                return await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "authToken");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error obteniendo token: {ex.Message}");
                return null;
            }
        }

        public async Task Logout()
        {
            try
            {
                await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "authToken");
                _httpClient.DefaultRequestHeaders.Authorization = null;
                Console.WriteLine("Logout exitoso - token removido");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error durante logout: {ex.Message}");
            }
        }

        public async Task<bool> IsAuthenticated()
        {
            try
            {
                var token = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "authToken");
                return !string.IsNullOrEmpty(token);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error verificando autenticacion: {ex.Message}");
                return false;
            }
        }

        public async Task DebugAuthStatus()
        {
            try
            {
                var token = await GetToken();
                Console.WriteLine($"🔍 Debug Auth Status:");
                Console.WriteLine($"   - Token exists: {!string.IsNullOrEmpty(token)}");
                Console.WriteLine($"   - Token length: {token?.Length}");
                Console.WriteLine($"   - HttpClient Authorization: {_httpClient.DefaultRequestHeaders.Authorization != null}");

                if (_httpClient.DefaultRequestHeaders.Authorization != null)
                {
                    Console.WriteLine($"   - Auth Scheme: {_httpClient.DefaultRequestHeaders.Authorization.Scheme}");
                    Console.WriteLine($"   - Auth Parameter: {_httpClient.DefaultRequestHeaders.Authorization.Parameter?.Substring(0, Math.Min(20, _httpClient.DefaultRequestHeaders.Authorization.Parameter.Length))}...");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"💥 Debug Auth Error: {ex.Message}");
            }
        }
    }
}