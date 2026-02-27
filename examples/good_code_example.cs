// ============================================================
// ✅ EJEMPLO CORREGIDO — Output esperado del skill
// Aplica todas las best practices de .NET 8/10
// ============================================================

using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;

namespace MyApp.Services;

public interface IExternalApiService
{
    Task<string?> GetUserDataAsync(string userId, string token, CancellationToken cancellationToken = default);
    Task SyncDataAsync(CancellationToken cancellationToken = default);
    Task<string> UploadFileAsync(string filePath, string token, CancellationToken cancellationToken = default);
    Task<string?> GetConfigAsync(string key, CancellationToken cancellationToken = default);
    Task<List<string>> GetMultipleUsersAsync(List<string> userIds, CancellationToken cancellationToken = default);
}

// ✅ Registrado como Scoped (no Singleton) — sin estado mutable compartido
// builder.Services.AddHttpClient<ExternalApiService>(client => { ... });
// builder.Services.AddScoped<IExternalApiService, ExternalApiService>();
public class ExternalApiService : IExternalApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ExternalApiService> _logger;

    // ✅ Sin estado mutable — sin campos de instancia que cambien
    public ExternalApiService(HttpClient httpClient, ILogger<ExternalApiService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    // ✅ FIX 1: async Task (no void, no .Result)
    // ✅ FIX 2: Headers por petición con HttpRequestMessage (no DefaultRequestHeaders)
    // ✅ FIX 3: CancellationToken propagado
    // ✅ FIX 4: using en HttpResponseMessage
    public async Task<string?> GetUserDataAsync(
        string userId, string token, CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/users/{userId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-User-Id", userId);

        using var response = await _httpClient.SendAsync(request, cancellationToken)
            .ConfigureAwait(false);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    }

    // ✅ FIX 5: async Task (no async void)
    // ✅ FIX 6: CancellationToken
    // ✅ FIX 7: Captura específica de excepciones con logging estructurado
    // ✅ FIX 8: StringBuilder en lugar de concatenación
    // ✅ FIX 9: No usa new HttpClient() — usa el inyectado
    public async Task SyncDataAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient
                .GetAsync("https://api.example.com/sync", cancellationToken)
                .ConfigureAwait(false);

            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadAsStringAsync(cancellationToken)
                .ConfigureAwait(false);

            // ✅ StringBuilder para concatenación en bucle
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < 100; i++)
                sb.AppendLine($"Item {i}: {result}");

            _logger.LogInformation("Sync completado. Registros procesados: {Count}", 100);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error de red durante SyncData. StatusCode: {StatusCode}",
                ex.StatusCode);
            throw;
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "Timeout durante SyncData");
            throw new TimeoutException("SyncData excedió el tiempo límite.", ex);
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("SyncData cancelado por el cliente");
            throw;
        }
    }

    // ✅ FIX 10: MultipartFormDataContent con using
    // ✅ FIX 11: StreamContent y fileStream con using/await using
    // ✅ FIX 12: Headers por petición (no DefaultRequestHeaders)
    // ✅ FIX 13: EnsureSuccessStatusCode + captura específica
    public async Task<string> UploadFileAsync(
        string filePath, string token, CancellationToken cancellationToken = default)
    {
        await using var fileStream = File.OpenRead(filePath);
        using var multipart = new MultipartFormDataContent();
        using var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/octet-stream");

        multipart.Add(fileContent, "file", Path.GetFileName(filePath));
        multipart.Add(new StringContent("some-value"), "metadata");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/upload");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = multipart;

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken)
                .ConfigureAwait(false);

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            _logger.LogWarning("Token inválido al subir archivo {FileName}", Path.GetFileName(filePath));
            throw new UnauthorizedAccessException("Token expirado o inválido.", ex);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error al subir archivo {FileName}. StatusCode: {StatusCode}",
                Path.GetFileName(filePath), ex.StatusCode);
            throw;
        }
    }

    // ✅ FIX 14: async Task<T> de extremo a extremo (no GetAwaiter().GetResult())
    // ✅ FIX 15: Logging estructurado
    public async Task<string?> GetConfigAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient
                .GetAsync($"/api/config/{key}", cancellationToken)
                .ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogWarning("Config key {Key} no encontrada", key);
                return null;
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error obteniendo config {Key}. StatusCode: {StatusCode}",
                key, ex.StatusCode);
            throw;
        }
    }

    // ✅ FIX 16: Task.WhenAll para paralelismo (no await en bucle)
    public async Task<List<string>> GetMultipleUsersAsync(
        List<string> userIds, CancellationToken cancellationToken = default)
    {
        var tasks = userIds.Select(id =>
            _httpClient.GetStringAsync($"/api/users/{id}", cancellationToken));

        var results = await Task.WhenAll(tasks).ConfigureAwait(false);
        return [.. results];
    }

    // ✅ FIX 17: Stream con await using
    public async Task<MyDto?> DeserializeResponseAsync(
        HttpResponseMessage response, CancellationToken cancellationToken = default)
    {
        await using var stream = await response.Content
            .ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);

        return await System.Text.Json.JsonSerializer
            .DeserializeAsync<MyDto>(stream, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }
}

public class MyDto
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}