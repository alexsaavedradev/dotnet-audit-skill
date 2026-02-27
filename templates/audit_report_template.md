# 🔍 Reporte de Auditoría Técnica .NET 8/10

**Archivo/Proyecto**: `{ARCHIVO_O_PROYECTO}`
**Fecha**: {FECHA}
**Auditor**: Arquitecto de Software Senior .NET (Claude Code Skill)

---

## 📊 Resumen Ejecutivo

| Métrica                 | Valor                  |
| ----------------------- | ---------------------- |
| 🔴 Críticos             | {COUNT_CRITICAL}       |
| 🟠 Altos                | {COUNT_HIGH}           |
| 🟡 Medios               | {COUNT_MEDIUM}         |
| 🟢 Bajos                | {COUNT_LOW}            |
| **Puntuación de Salud** | **{HEALTH_SCORE}/100** |

> **Diagnóstico General**: {DIAGNOSTICO_GENERAL}

---

## 🔴 Hallazgos Críticos

> Deben resolverse **antes del próximo deploy a producción**.

### [CRIT-001] {TITULO_HALLAZGO}

- **Módulo**: {MODULO} (Thread Safety / Async-Await / HttpClient / Resiliencia / Memory)
- **Archivo**: `{ARCHIVO}.cs` — Línea {LINEA}, Método `{METODO}()`
- **Impacto en Producción**: {DESCRIPCION_IMPACTO}

**Código Problemático**:

```csharp
{CODIGO_PROBLEMATICO}
```

**Corrección Recomendada**:

```csharp
{CODIGO_CORREGIDO}
```

---

## 🟠 Hallazgos Altos

> Deben resolverse en el **próximo sprint**.

### [HIGH-001] {TITULO_HALLAZGO}

- **Módulo**: {MODULO}
- **Archivo**: `{ARCHIVO}.cs` — Línea {LINEA}
- **Impacto**: {DESCRIPCION_IMPACTO}

**Código Problemático**:

```csharp
{CODIGO_PROBLEMATICO}
```

**Corrección Recomendada**:

```csharp
{CODIGO_CORREGIDO}
```

---

## 🟡 Hallazgos Medios

> Planificar para el **próximo mes**.

### [MED-001] {TITULO_HALLAZGO}

- **Módulo**: {MODULO}
- **Archivo**: `{ARCHIVO}.cs` — Línea {LINEA}
- **Impacto**: {DESCRIPCION_IMPACTO}

**Corrección Recomendada**:

```csharp
{CODIGO_CORREGIDO}
```

---

## 🟢 Hallazgos Bajos / Mejoras

> Mejoras de calidad y mantenibilidad.

### [LOW-001] {TITULO_HALLAZGO}

- **Módulo**: {MODULO}
- **Sugerencia**: {SUGERENCIA}

---

## ✅ Buenas Prácticas Detectadas

> Patrones correctos encontrados en el código (refuerzo positivo).

- ✅ {BUENA_PRACTICA_1}
- ✅ {BUENA_PRACTICA_2}

---

## 📋 Plan de Acción Priorizado

| Prioridad | Hallazgo   | Esfuerzo Estimado | Responsable   |
| --------- | ---------- | ----------------- | ------------- |
| 🔴 P1     | {HALLAZGO} | {HORAS}h          | {RESPONSABLE} |
| 🟠 P2     | {HALLAZGO} | {HORAS}h          | {RESPONSABLE} |
| 🟡 P3     | {HALLAZGO} | {HORAS}h          | {RESPONSABLE} |

---

## 📚 Referencias

- [Microsoft Docs: IHttpClientFactory](https://learn.microsoft.com/en-us/dotnet/core/extensions/httpclient-factory)
- [Microsoft Docs: Async/Await Best Practices](https://learn.microsoft.com/en-us/archive/msdn-magazine/2013/march/async-await-best-practices-in-asynchronous-programming)
- [Microsoft Docs: Thread Safety in .NET](https://learn.microsoft.com/en-us/dotnet/standard/threading/managed-threading-best-practices)
- [Polly Resilience Library](https://github.com/App-vNext/Polly)
- [Microsoft Docs: Memory Management](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/memory-management-and-gc)

---

_Generado por el skill `@dotnet-audit` para Claude Code_
