using HospitalQueueSystem.Blazor.Services;
using HospitalQueueSystem.Models;
using System.Net.Http.Json;

public class ClinicasService
{
    private readonly HttpClient _http;
    private readonly AuthService _authService;

    public ClinicasService(HttpClient http, AuthService authService)
    {
        _http = http;
        _authService = authService;
    }

    public async Task<List<Clinica>> GetClinicas()
    {
        try
        {
            await _authService.SetAuthorizationHeader();
            return await _http.GetFromJsonAsync<List<Clinica>>("api/clinicas") ?? new List<Clinica>();
        }
        catch
        {
            return new List<Clinica>();
        }
    }
}