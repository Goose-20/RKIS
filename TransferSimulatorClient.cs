using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace sergeev_code;

public sealed class TransferSimulatorClient
{
    private readonly HttpClient _http = new()
    {
        // ВНИМАНИЕ: Замените этот адрес на тот, что указан в файле api_info.pdf
        BaseAddress = new Uri("http://localhost:5000/") 
    };

    public async Task<string> GetDataAsync()
    {
        // ВНИМАНИЕ: Замените "api/data" на реальный эндпоинт из api_info.pdf
        return await _http.GetStringAsync("api/data"); 
    }

    public async Task SendResultAsync(string inn, bool valid, string message)
    {
        var payload = new { inn, valid, message };
        // ВНИМАНИЕ: Замените "api/result" на реальный эндпоинт из api_info.pdf
        await _http.PostAsJsonAsync("api/result", payload); 
    }
}