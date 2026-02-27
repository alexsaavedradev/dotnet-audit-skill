# Módulo 4: Resiliencia y Manejo de Excepciones

## Objetivo

Detectar manejo silencioso de errores, catch genéricos que ocultan fallos, ausencia de logging estructurado y falta de captura de excepciones específicas de red.

## Patrones a Detectar

### 🔴 CRITICAL — Catch vacío o silencioso

```csharp
// ❌ CRÍTICO: Oculta errores completamente
try
{
    await _httpClient.PostAsync(url, content);
}
catch (Exception)
{
    // silencio total — el error desaparece
}

// ❌ También peligroso
catch (Exception ex) { return null; }
catch (Exception ex) { return false; }
```

**Impacto**: Fallos en producción son invisibles. Imposible diagnosticar problemas.

**Corrección**:

```csharp
// ✅ Captura específica con logging estructurado
try
{
    var response = await _httpClient.PostAsync(url, content, cancellationToken);
    response.EnsureSuccessStatusCode();
    return await response.Content.ReadFromJsonAsync<MyDto>(cancellationToken);
}
catch (HttpRequestException ex)
{
    _logger.LogError(ex, "Error de red al llamar {Url}. StatusCode: {StatusCode}",
        url, ex.StatusCode);
    throw; // re-lanzar para que el caller decida
}
catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
{
    _logger.LogError(ex, "Timeout al llamar {Url}", url);
    throw new TimeoutException($"La llamada a {url} excedió el tiempo límite.", ex);
}
catch (TaskCanceledException)
{
    _logger.LogWarning("Petición a {Url} cancelada por el cliente", url);
    throw; // cancelación legítima del usuario
}
```

### 🔴 CRITICAL — No distinguir Timeout de Cancelación

```csharp
// ❌ TaskCanceledException puede ser timeout O cancelación del usuario
catch (TaskCanceledException ex)
{
    _logger.LogError("Operación cancelada"); // ¿fue timeout o el usuario?
}
```

**Corrección**: Verificar `cancellationToken.IsCancellationRequested` para distinguir ambos casos (ver ejemplo arriba).

### 🟠 HIGH — Catch genérico de Exception sin re-throw

```csharp
// ❌ Captura todo pero no re-lanza ni transforma apropiadamente
catch (Exception ex)
{
    _logger.LogError(ex, "Error");
    return StatusCode(500); // pierde el contexto del error
}
```

**Corrección**: Usar middleware global de excepciones en lugar de try/catch en cada controlador:

```csharp
// ✅ Program.cs — manejo centralizado
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        _logger.LogError(exception, "Unhandled exception");
        context.Response.StatusCode = exception switch
        {
            HttpRequestException => StatusCodes.Status502BadGateway,
            TimeoutException => StatusCodes.Status504GatewayTimeout,
            UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError
        };
        await context.Response.WriteAsJsonAsync(new { error = exception?.Message });
    });
});
```

### 🟠 HIGH — No capturar HttpRequestException con StatusCode

```csharp
// ❌ No aprovecha la información del StatusCode HTTP
catch (HttpRequestException ex)
{
    throw new Exception("Error HTTP"); // pierde el StatusCode
}
```

**Corrección**:

```csharp
// ✅ .NET 5+ HttpRequestException tiene StatusCode
catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
{
    _logger.LogWarning("Token expirado o inválido para {Url}", url);
    throw new UnauthorizedAccessException("Credenciales inválidas.", ex);
}
catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
{
    return null; // recurso no encontrado es un caso válido
}
```

### 🟡 MEDIUM — Logging sin contexto estructurado

```csharp
// ❌ String interpolation en logs — no es queryable en Seq/Splunk/ELK
_logger.LogError($"Error llamando a {url}: {ex.Message}");
```

**Corrección**:

```csharp
// ✅ Message templates estructurados
_logger.LogError(ex, "Error llamando a {Url} con método {Method}", url, method);
```

### 🟡 MEDIUM — Ausencia de correlación de requests

```csharp
// ❌ Sin CorrelationId es imposible trazar un request en logs distribuidos
_httpClient.DefaultRequestHeaders.Add("X-Correlation-Id", Guid.NewGuid().ToString());
// Además: modifica DefaultRequestHeaders (doble problema)
```

**Corrección**: Usar `DelegatingHandler` para inyectar CorrelationId automáticamente:

```csharp
// ✅ Handler de correlación
public class CorrelationIdHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _contextAccessor;

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var correlationId = _contextAccessor.HttpContext?
            .Request.Headers["X-Correlation-Id"].FirstOrDefault()
            ?? Guid.NewGuid().ToString();

        request.Headers.TryAddWithoutValidation("X-Correlation-Id", correlationId);
        return base.SendAsync(request, cancellationToken);
    }
}
```

## Checklist de Verificación

- \[ \] ¿Existen bloques `catch` vacíos o que retornan `null`/`false` silenciosamente?

- \[ \] ¿Se captura `HttpRequestException` específicamente?

- \[ \] ¿Se distingue `TaskCanceledException` por timeout vs cancelación del usuario?

- \[ \] ¿Se usa logging estructurado (message templates, no interpolación)?

- \[ \] ¿Existe middleware global de excepciones (`UseExceptionHandler`)?

- \[ \] ¿Se propaga el `CorrelationId` en llamadas HTTP salientes?

- \[ \] ¿Se aprovecha `HttpRequestException.StatusCode` para lógica de negocio?
