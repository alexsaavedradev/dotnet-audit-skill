# 🔍 .NET 8/10 Web App Audit Skill — Claude Code

Skill para Claude Code que actúa como **Arquitecto de Software Senior en .NET 8/10**, realizando auditorías técnicas enfocadas en rendimiento, estabilidad y seguridad.

## 📁 Estructura

```
dotnet-audit-skill/
├── README.md
├── skill.json                  # Definición del skill para Claude Code
├── prompts/
│   ├── system_prompt.md        # Prompt principal del arquitecto
│   ├── thread_safety.md        # Módulo: Thread Safety
│   ├── async_await.md          # Módulo: Async/Await Best Practices
│   ├── httpclient.md           # Módulo: HttpClient Management
│   ├── resiliencia.md          # Módulo: Resiliencia y Excepciones
│   └── memory_resources.md     # Módulo: Memory & Resource Management
├── examples/
│   ├── bad_code_example.cs     # Código con antipatrones (input de prueba)
│   └── good_code_example.cs    # Código corregido (output esperado)
└── templates/
    └── audit_report_template.md # Plantilla del reporte de auditoría
```

## 🚀 Instalación en Claude Code

1. Copia la carpeta `dotnet-audit-skill/` a tu proyecto.
2. Registra el skill en Claude Code apuntando a `skill.json`.
3. Invoca el skill con: `@dotnet-audit <ruta-del-archivo-o-carpeta>`

## 🎯 Puntos de Auditoría

| #   | Área                 | Descripción                                                    |
| --- | -------------------- | -------------------------------------------------------------- |
| 1   | **Thread Safety**    | Condiciones de carrera en objetos compartidos                  |
| 2   | **Async/Await**      | Deadlocks por `.Result`, `.Wait()`, `GetAwaiter().GetResult()` |
| 3   | **HttpClient**       | Socket Exhaustion, headers por petición                        |
| 4   | **Resiliencia**      | Manejo de `HttpRequestException`, `TaskCanceledException`      |
| 5   | **Memory/Resources** | `IDisposable`, `using`, `MultipartFormDataContent`             |
