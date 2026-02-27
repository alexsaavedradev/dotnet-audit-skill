# Módulo 3: HttpClient Management

## Objetivo

Detectar patrones incorrectos de uso de HttpClient que causan Socket Exhaustion, DNS stale y headers compartidos entre requests.

## Patrones a Detectar

### 🔴 CRITICAL — Instanciación directa de HttpClient (Socket Exhaustion)

```csharp
// ❌ CRÍTICO: Agota los sockets disponibles del SO
public class MyService
{
    public async Task<string> GetDataAsync()
    {
        using var client = new HttpClient(); // ¡NUNCA hacer esto!
        return await client.GetStringAsync("https://api.example.com");
    }
}
```

**Impacto**: Cada instancia abre un socket TCP. Aunque se llame `Dispose()`, el socket permanece en estado TIME_WAIT por minutos, agotando los puertos disponibles.

**Corrección**:

```csharp
// ✅ OPCIÓN 1: IHttpClientFactory (recomendado)
public class MyService
{
    private readonly IHttpClientFactory _factory;
    public MyService(IHttpClientFactory factory) => _factory = factory;

    public async Task<string> GetDataAsync()
    {
        var client = _factory.CreateClient("MyApi");
        return await client.GetStringAsync("https://api.example.com");
    }
}

// ✅ OPCIÓN 2: Named/Typed Client via DI
// Program.cs
builder.Services.AddHttpClient<MyTypedService>(client =>
{
    client.BaseAddress = new Uri("https://api.example.com");
    client.Timeout = TimeSpan.FromSeconds(30);
});
```

### 🔴 CRITICAL — Modificación de DefaultRequestHeaders en runtime

```csharp
// ❌ Race condition en concurrencia
_httpClient.DefaultRequestHeaders.Authorization =
    new AuthenticationHeaderValue("Bearer", token);
_httpClient.DefaultRequestHeaders.Add("X-Tenant-Id", tenantId);
```

**Corrección**:

```csharp
// ✅ Headers por petición usando HttpRequestMessage
using var request = new HttpRequestMessage(HttpMethod.Post, "/api/data");
request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
request.Headers.Add("X-Tenant-Id", tenantId);
request.Content = JsonContent.Create(payload);

using var response = await _httpClient.SendAsync(request, cancellationToken);
```

### 🟠 HIGH — HttpClient sin Timeout configurado

```csharp
// ❌ Timeout por defecto es 100 segundos — demasiado para APIs web
var client = _factory.CreateClient();
```

**Corrección**:

```csharp
// ✅ Configurar timeout apropiado
builder.Services.AddHttpClient("MyApi", client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});
```

### 🟠 HIGH — No verificar response.IsSuccessStatusCode

```csharp
// ❌ Silencia errores HTTP 4xx/5xx
var response = await _httpClient.GetAsync(url);
var content = await response.Content.ReadAsStringAsync();
```

**Corrección**:

```csharp
// ✅ Lanzar excepción en errores HTTP
var response = await _httpClient.GetAsync(url, cancellationToken);
response.EnsureSuccessStatusCode(); // lanza HttpRequestException en 4xx/5xx
var content = await response.Content.ReadAsStringAsync(cancellationToken);
```

### 🟡 MEDIUM — Ausencia de Polly para resiliencia en HttpClient

```csharp
// ❌ Sin retry ni circuit breaker
builder.Services.AddHttpClient<MyService>();
```

**Corrección**:

```csharp
// ✅ Con Polly (Microsoft.Extensions.Http.Polly)
builder.Services.AddHttpClient<MyService>()
    .AddTransientHttpErrorPolicy(policy =>
        policy.WaitAndRetryAsync(3, retryAttempt =>
            TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))))
    .AddTransientHttpErrorPolicy(policy =>
        policy.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)));
```

### 🟡 MEDIUM — BaseAddress mal configurada (sin trailing slash)

```csharp
// ❌ Puede causar rutas incorrectas
client.BaseAddress = new Uri("https://api.example.com/v1");
// Al hacer GetAsync("users") → https://api.example.com/users (¡pierde /v1!)
```

**Corrección**:

```csharp
// ✅ Siempre trailing slash en BaseAddress
client.BaseAddress = new Uri("https://api.example.com/v1/");
// GetAsync("users") → https://api.example.com/v1/users ✓
```

## Checklist de Verificación

- [ ] ¿Se instancia `new HttpClient()` directamente?
- [ ] ¿Se usa `IHttpClientFactory` o Typed/Named Clients?
- [ ] ¿Se modifican `DefaultRequestHeaders` en runtime?
- [ ] ¿Se usa `HttpRequestMessage` para headers por petición?
- [ ] ¿Está configurado el `Timeout` del cliente?
- [ ] ¿Se llama `EnsureSuccessStatusCode()` o se verifica `IsSuccessStatusCode`?
- [ ] ¿Existe política de retry/circuit breaker con Polly?
- [ ] ¿La `BaseAddress` tiene trailing slash?
