# Módulo 5: Memory & Resource Management

## Objetivo

Detectar fugas de memoria, objetos IDisposable no liberados, mal uso de MultipartFormDataContent y patrones que generan presión innecesaria en el Garbage Collector.

## Patrones a Detectar

### 🔴 CRITICAL — HttpResponseMessage sin Dispose

```csharp
// ❌ Fuga de memoria: el stream del response no se libera
var response = await _httpClient.GetAsync(url);
var content = await response.Content.ReadAsStringAsync();
// response nunca se dispone
```

**Corrección**:

```csharp
// ✅ using garantiza Dispose aunque haya excepción
using var response = await _httpClient.GetAsync(url, cancellationToken);
response.EnsureSuccessStatusCode();
var content = await response.Content.ReadAsStringAsync(cancellationToken);
```

### 🔴 CRITICAL — MultipartFormDataContent sin Dispose

```csharp
// ❌ Los streams internos no se liberan
var multipart = new MultipartFormDataContent();
multipart.Add(new StringContent(value), "field");
multipart.Add(new StreamContent(fileStream), "file", fileName);
await _httpClient.PostAsync(url, multipart);
// multipart y sus contenidos internos nunca se disponen
```

**Corrección**:

```csharp
// ✅ using en MultipartFormDataContent y sus partes
await using var fileStream = File.OpenRead(filePath);
using var multipart = new MultipartFormDataContent();
using var fileContent = new StreamContent(fileStream);
fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/octet-stream");

multipart.Add(new StringContent(value), "field");
multipart.Add(fileContent, "file", Path.GetFileName(filePath));

using var response = await _httpClient.PostAsync(url, multipart, cancellationToken);
response.EnsureSuccessStatusCode();
```

### 🔴 CRITICAL — Stream no cerrado después de lectura

```csharp
// ❌ Stream abierto indefinidamente
var stream = await response.Content.ReadAsStreamAsync();
var result = await JsonSerializer.DeserializeAsync<MyDto>(stream);
// stream nunca se cierra
```

**Corrección**:

```csharp
// ✅
await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
var result = await JsonSerializer.DeserializeAsync<MyDto>(stream, cancellationToken: cancellationToken);
```

### 🟠 HIGH — DbContext con lifetime incorrecto

```csharp
// ❌ DbContext como Singleton causa problemas de concurrencia y memoria
builder.Services.AddSingleton<AppDbContext>();
```

**Corrección**:

```csharp
// ✅ DbContext siempre como Scoped
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));
// AddDbContext registra como Scoped por defecto
```

### 🟠 HIGH — Concatenación de strings en bucles (presión en GC)

```csharp
// ❌ Crea N objetos string intermedios en el heap
string result = "";
foreach (var item in items)
{
    result += item.ToString() + ", ";
}
```

**Corrección**:

```csharp
// ✅ StringBuilder o string.Join
var sb = new StringBuilder();
foreach (var item in items)
    sb.Append(item).Append(", ");
var result = sb.ToString();

// O más simple:
var result = string.Join(", ", items);
```

### 🟠 HIGH — Large Object Heap (LOH) — arrays/buffers grandes sin pooling

```csharp
// ❌ Objetos > 85KB van al LOH y no se compactan automáticamente
var buffer = new byte[1024 * 1024]; // 1MB — va al LOH
```

**Corrección**:

```csharp
// ✅ ArrayPool para buffers temporales grandes
var buffer = ArrayPool<byte>.Shared.Rent(1024 * 1024);
try
{
    // usar buffer
}
finally
{
    ArrayPool<byte>.Shared.Return(buffer);
}
```

### 🟡 MEDIUM — IAsyncDisposable no usado con await using

```csharp
// ❌ No libera recursos async correctamente
using var context = new AppDbContext(options); // debería ser await using
```

**Corrección**:

```csharp
// ✅ Para tipos que implementan IAsyncDisposable
await using var context = new AppDbContext(options);
```

### 🟡 MEDIUM — MemoryStream no dispuesto

```csharp
// ❌
var ms = new MemoryStream();
await JsonSerializer.SerializeAsync(ms, data);
var bytes = ms.ToArray();
// ms nunca se dispone
```

**Corrección**:

```csharp
// ✅
using var ms = new MemoryStream();
await JsonSerializer.SerializeAsync(ms, data, cancellationToken: cancellationToken);
return ms.ToArray();
```

### 🟢 LOW — Uso de string en lugar de ReadOnlySpan/Memory para parsing

```csharp
// ❌ Crea substrings innecesarios
var part = fullString.Substring(0, 10);
```

**Corrección**:

```csharp
// ✅ Sin allocations
var part = fullString.AsSpan(0, 10);
```

## Checklist de Verificación

- \[ \] ¿`HttpResponseMessage` se dispone con `using`?

- \[ \] ¿`MultipartFormDataContent` y sus partes se disponen correctamente?

- \[ \] ¿Los `Stream` se cierran con `using` o `await using`?

- \[ \] ¿`DbContext` está registrado como `Scoped`?

- \[ \] ¿Se usa `StringBuilder` o `string.Join` en lugar de concatenación en bucles?

- \[ \] ¿Se usa `ArrayPool<T>` para buffers grandes temporales?

- \[ \] ¿Los tipos `IAsyncDisposable` usan `await using`?

- \[ \] ¿`MemoryStream` se dispone correctamente?
