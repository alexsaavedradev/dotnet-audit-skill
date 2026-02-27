// ============================================================
// ❌ EJEMPLO CON ANTIPATRONES — Input para probar el skill
// Este archivo contiene TODOS los problemas que el skill detecta
// ============================================================

using System.Net.Http.Headers;
using System.Text;

namespace MyApp.Services;

// 🔴 PROBLEMA: Servicio registrado como Singleton con estado mutable
public class ExternalApiService
{
    private readonly HttpClient _httpClient;
    private string _currentToken; // estado mutable en singleton
    private static List<string> _requestLog = new(); // campo estático mutable

    public ExternalApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    // 🔴 PROBLEMA 1: Modifica DefaultRequestHeaders (Thread Safety + HttpClient)
    // 🔴 PROBLEMA 2: Usa .Result (Deadlock)
    public string GetUserData(string userId, string token)
    {
        // Race condition: otro thread puede leer estos headers mientras se modifican
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        _httpClient.DefaultRequestHeaders.Add("X-User-Id", userId);

        // Deadlock garantizado en ASP.NET bajo carga
        var response = _httpClient.GetAsync($"/api/users/{userId}").Result;
        var content = response.Content.ReadAsStringAsync().Result;

        return content;
    }

    // 🔴 PROBLEMA 3: async void (excepciones no capturables)
    // 🟠 PROBLEMA 4: Sin CancellationToken
    // 🔴 PROBLEMA 5: Catch silencioso
    public async void SyncDataAsync()
    {
        try
        {
            // 🔴 PROBLEMA 6: new HttpClient() directamente (Socket Exhaustion)
            using var tempClient = new HttpClient();
            var result = await tempClient.GetStringAsync("https://api.example.com/sync");

            // 🟡 PROBLEMA 7: Concatenación en bucle (presión GC)
            string log = "";
            for (int i = 0; i < 100; i++)
            {
                log += $"Item {i}: {result}\n";
            }

            _requestLog.Add(log); // acceso no sincronizado a lista estática
        }
        catch (Exception)
        {
            // ❌ Silencio total — el error desaparece
        }
    }

    // 🔴 PROBLEMA 8: MultipartFormDataContent sin Dispose
    // 🟠 PROBLEMA 9: No verifica IsSuccessStatusCode
    // 🔴 PROBLEMA 10: No captura HttpRequestException ni TaskCanceledException
    public async Task<string> UploadFileAsync(string filePath, string token)
    {
        // Modifica DefaultRequestHeaders de nuevo (race condition)
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        // MultipartFormDataContent nunca se dispone
        var multipart = new MultipartFormDataContent();
        var fileStream = File.OpenRead(filePath); // stream nunca se cierra
        multipart.Add(new StreamContent(fileStream), "file", Path.GetFileName(filePath));
        multipart.Add(new StringContent("some-value"), "metadata");

        // HttpResponseMessage nunca se dispone
        var response = await _httpClient.PostAsync("/api/upload", multipart);

        // No verifica si fue exitoso
        var responseContent = await response.Content.ReadAsStringAsync();
        return responseContent;
    }

    // 🟠 PROBLEMA 11: GetAwaiter().GetResult() (bloqueo síncrono)
    // 🟡 PROBLEMA 12: Logging con interpolación (no estructurado)
    public string GetConfig(string key)
    {
        try
        {
            var result = FetchConfigAsync(key).GetAwaiter().GetResult();
            return result;
        }
        catch (Exception ex)
        {
            // ❌ Logging no estructurado
            Console.WriteLine($"Error obteniendo config {key}: {ex.Message}");
            return null;
        }
    }

    // 🟡 PROBLEMA 13: await en bucle sin paralelismo
    public async Task<List<string>> GetMultipleUsersAsync(List<string> userIds)
    {
        var results = new List<string>();
        foreach (var id in userIds)
        {
            // Secuencial cuando podría ser paralelo
            var user = await _httpClient.GetStringAsync($"/api/users/{id}");
            results.Add(user);
        }
        return results;
    }

    // 🔴 PROBLEMA 14: Stream no cerrado
    public async Task<MyDto> DeserializeResponseAsync(HttpResponseMessage response)
    {
        var stream = await response.Content.ReadAsStreamAsync();
        // stream nunca se cierra con using
        return await System.Text.Json.JsonSerializer.DeserializeAsync<MyDto>(stream);
    }

    private async Task<string> FetchConfigAsync(string key)
    {
        return await _httpClient.GetStringAsync($"/api/config/{key}");
    }
}

public class MyDto
{
    public string Id { get; set; }
    public string Name { get; set; }
}