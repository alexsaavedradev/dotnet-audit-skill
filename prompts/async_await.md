# Módulo 2: Async/Await Best Practices

## Objetivo

Detectar bloqueos síncronos sobre código asíncrono que causan Deadlocks, thread starvation y degradación de rendimiento en aplicaciones [ASP.NET](http://ASP.NET) Core.

## Patrones a Detectar

### 🔴 CRITICAL — Deadlock por .Result / .Wait() en contexto [ASP.NET](http://ASP.NET)

```csharp
// ❌ DEADLOCK GARANTIZADO en ASP.NET clásico, degradación en Core
var result = GetDataAsync().Result;
someTask.Wait();
var value = GetValueAsync().GetAwaiter().GetResult();
```

**Impacto**: En [ASP.NET](http://ASP.NET) Core bajo carga, agota el ThreadPool causando timeouts en cascada.

**Corrección**:

```csharp
// ✅ CORRECTO — propagar async hasta el controlador
var result = await GetDataAsync();
```

### 🔴 CRITICAL — async void (fuera de event handlers)

```csharp
// ❌ Las excepciones no son capturables, crashea el proceso
public async void ProcessData() { ... }
```

**Corrección**:

```csharp
// ✅ Siempre Task o Task<T>
public async Task ProcessDataAsync() { ... }
```

### 🟠 HIGH — No usar CancellationToken

```csharp
// ❌ No respeta cancelación del cliente HTTP
public async Task<IActionResult> GetData()
{
    var result = await _service.GetAsync(); // sin CancellationToken
}
```

**Corrección**:

```csharp
// ✅ Propagar CancellationToken desde el controlador
public async Task<IActionResult> GetData(CancellationToken cancellationToken)
{
    var result = await _service.GetAsync(cancellationToken);
}
```

### 🟠 HIGH — ConfigureAwait(false) ausente en librerías

```csharp
// ❌ En código de librería/servicio (no en controladores)
await SomeOperationAsync(); // captura el contexto innecesariamente
```

**Corrección**:

```csharp
// ✅ En servicios y repositorios (no en UI/Controllers)
await SomeOperationAsync().ConfigureAwait(false);
```

### 🟡 MEDIUM — Task.Run innecesario en [ASP.NET](http://ASP.NET) Core

```csharp
// ❌ Desperdicia threads del ThreadPool
var result = await Task.Run(() => _repository.GetData());
```

**Corrección**: Usar directamente métodos async del repositorio.

### 🟡 MEDIUM — await dentro de bucles sin paralelismo

```csharp
// ❌ Secuencial cuando podría ser paralelo
foreach (var id in ids)
{
    var item = await _service.GetByIdAsync(id); // uno por uno
}
```

**Corrección**:

```csharp
// ✅ Paralelo con límite de concurrencia
var tasks = ids.Select(id => _service.GetByIdAsync(id));
var results = await Task.WhenAll(tasks);
```

### 🟢 LOW — Naming convention: métodos async sin sufijo "Async"

```csharp
// ❌ Confuso para el equipo
public async Task GetData() { }
```

**Corrección**: `public async Task GetDataAsync() { }`

## Checklist de Verificación

- \[ \] ¿Existe algún `.Result`, `.Wait()` o `GetAwaiter().GetResult()`?

- \[ \] ¿Hay métodos `async void` fuera de event handlers?

- \[ \] ¿Se propaga `CancellationToken` en toda la cadena async?

- \[ \] ¿Los métodos async en servicios usan `ConfigureAwait(false)`?

- \[ \] ¿Se usa `Task.WhenAll` para operaciones paralelas independientes?

- \[ \] ¿Los métodos async siguen la convención de sufijo `Async`?
