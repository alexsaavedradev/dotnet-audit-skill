# Módulo 1: Thread Safety

## Objetivo

Detectar condiciones de carrera, accesos no sincronizados a estado compartido y modificaciones inseguras a objetos inyectados en entornos concurrentes.

## Patrones a Detectar

### 🔴 CRITICAL — Modificación de HttpClient.DefaultRequestHeaders

```csharp
// ❌ PELIGROSO: DefaultRequestHeaders es compartido entre todas las peticiones
_httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
_httpClient.DefaultRequestHeaders.Add("X-Custom", value);
_httpClient.DefaultRequestHeaders.Clear();
```

**Impacto**: En entornos con múltiples requests concurrentes, un thread puede leer headers modificados por otro thread, causando autenticaciones cruzadas o pérdida de headers.

**Corrección**: Usar `HttpRequestMessage` con headers por petición:

```csharp
// ✅ CORRECTO
using var request = new HttpRequestMessage(HttpMethod.Get, url);
request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
var response = await _httpClient.SendAsync(request);
```

### 🔴 CRITICAL — Campos estáticos mutables sin sincronización

```csharp
// ❌ PELIGROSO
private static List<string> _cache = new();
private static Dictionary<string, object> _sharedState = new();
```

**Corrección**: Usar `ConcurrentDictionary`, `ConcurrentBag`, o `IMemoryCache` con locks apropiados.

### 🟠 HIGH — Singleton con estado mutable

```csharp
// ❌ PELIGROSO: Servicio registrado como Singleton con campo mutable
public class MyService  // registrado como AddSingleton
{
    private string _currentUser; // estado compartido entre todos los requests
}
```

**Corrección**: Usar `Scoped` para servicios con estado por request, o `IHttpContextAccessor` correctamente.

### 🟠 HIGH — Lazy<T> sin thread-safety

```csharp
// ❌ Puede inicializarse múltiples veces
private static Lazy<MyService> _instance = new Lazy<MyService>(() => new MyService());
```

**Corrección**: `new Lazy<MyService>(() => new MyService(), LazyThreadSafetyMode.ExecutionAndPublication)`

### 🟡 MEDIUM — Uso de `lock` en objetos públicos o strings

```csharp
// ❌ PELIGROSO
lock ("mi-lock-string") { }
lock (this) { }
```

**Corrección**: Usar un objeto privado dedicado: `private readonly object _lockObj = new();`

## Checklist de Verificación

- \[ \] ¿Se modifican `DefaultRequestHeaders` de `HttpClient`?

- \[ \] ¿Existen campos estáticos mutables (`static List`, `static Dictionary`)?

- \[ \] ¿Servicios Singleton tienen estado mutable por request?

- \[ \] ¿Se usan colecciones thread-safe (`ConcurrentDictionary`, `ImmutableList`) donde corresponde?

- \[ \] ¿Los locks usan objetos privados dedicados?

- \[ \] ¿Se usa `Interlocked` para operaciones atómicas en contadores?
