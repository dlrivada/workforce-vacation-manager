# ADR-025: Blazor WebAssembly como Frontend para piloto-Net

**Estado:** Aceptado

**Fecha:** 2025-01-25

**Decisores:** .NET Team Lead, Frontend Lead

**Historia Técnica:** Aprovechar C# a través de todo el stack para implementación de piloto-Net

---

## Contexto

La implementación piloto-Net (backend .NET 9) necesita un frontend web moderno para gestión de vacaciones. El equipo quiere explorar desarrollo full-stack en C# usando Blazor WebAssembly.

Fuerzas en juego:

- **Compartir código**: DTOs del backend y lógica de validación podrían compartirse con frontend
- **Seguridad de tipos**: Seguridad de tipos end-to-end desde base de datos hasta UI
- **Habilidades del equipo**: Equipo .NET cómodo con C#, menos con JavaScript/TypeScript
- **Rendimiento**: Tamaño de bundle inicial vs trade-offs de rendimiento runtime
- **Madurez del ecosistema**: Blazor WebAssembly es relativamente nuevo (lanzamiento 2020)
- **Flexibilidad**: Necesita opción de frontend alternativo (React) para comparación

Situación actual:

- **piloto-NodeJs**: Usa React en puerto 5173
- **piloto-Net**: Necesita frontend en puerto 5174
- **Requisito**: Soportar tanto Blazor como React para piloto-Net (Blazor preferido)

---

## Decisión

Adoptar Blazor WebAssembly como frontend PRINCIPAL para piloto-Net, con React como alternativa:

**Stack Blazor WebAssembly:**

- **.NET 9 SDK**: Últimas características y mejoras de rendimiento de Blazor
- **C# 13**: Lenguaje compartido entre frontend y backend
- **HttpClient**: Cliente HTTP integrado para llamadas a API
- **Inyección de Dependencias**: Mismos patrones DI que backend
- **Modelo de Componentes**: Similar a React (componentes, parámetros, ciclo de vida)

**Estructura del Proyecto:**

```
frontend-blazor/
├── wwwroot/
│   ├── appsettings.json      # Configuración URL API
│   └── index.html            # Punto de entrada
├── Pages/
│   ├── Home.razor            # Landing page
│   ├── Worker.razor          # Solicitar día/semana
│   ├── HR.razor              # Consultar asignaciones
│   └── Admin.razor           # Stats, auditoría, duplicados
├── Shared/
│   ├── MainLayout.razor      # Layout wrapper
│   └── NavMenu.razor         # Navegación
├── Services/
│   └── VacationApiClient.cs  # Cliente API
├── Models/                   # DTOs compartidos del backend
└── Program.cs                # Host WebAssembly
```

**Deployment (Multi-stage Docker):**

1. **Build stage**: Usar `mcr.microsoft.com/dotnet/sdk:9.0` para compilar app Blazor
2. **Publish**: Generar archivos estáticos a `bin/Release/net9.0/publish/wwwroot`
3. **Serve stage**: Usar `nginx:alpine` para servir archivos estáticos
4. **Configuración nginx**: MIME types apropiados para `.wasm`, `.dll`, headers de cache

**Configuración de API:**

```json
// wwwroot/appsettings.json
{
  "ApiBaseUrl": "https://localhost:5000"
}
```

Cargado en runtime via `HttpClient.GetFromJsonAsync<AppConfig>("appsettings.json")`.

**Código Compartido:**

- **DTOs**: `Models/DTOs.cs` copiado del proyecto backend
- **Validación**: Reglas de FluentValidation pueden compartirse
- **Seguridad de tipos**: Cambios a DTOs del backend detectados en tiempo de compilación en frontend

---

## Consecuencias

### Consecuencias Positivas

- **Full-stack C#**: Lenguaje único a través de todo el stack reduce cambio de contexto
- **Compartir código**: DTOs, lógica de validación y métodos de utilidad reutilizables
- **Seguridad de tipos**: Verificaciones en tiempo de compilación previenen desajustes de contrato API
- **Sin JavaScript**: Equipo .NET no necesita aprender ecosistema JS/TS
- **Patrones familiares**: Mismo DI, async/await, LINQ que backend
- **Debugging**: Se puede debugear C# en DevTools del navegador con source maps
- **Modelo de componentes**: Componentes Razor similares a React (fácil de aprender)

### Consecuencias Negativas

- **Tamaño de bundle grande**: ~2MB descarga inicial (incluye runtime .NET en WebAssembly)
- **Carga inicial más lenta**: Toma 2-5 segundos en primera visita (mitigado por caché)
- **Compatibilidad de navegador**: Requiere navegadores modernos con soporte WebAssembly
- **Ecosistema limitado**: Menos librerías de componentes UI que React/Vue
- **Desafíos de SEO**: Rendering client-side (no es preocupación para herramientas internas)
- **Complejidad de build**: Build multi-stage Docker requerido

### Consecuencias Neutrales

- **Curva de aprendizaje**: Conceptos específicos de Blazor (RenderFragment, parámetros en cascada)
- **Debugging**: Debugging en navegador de C# es diferente de debugging de JavaScript
- **Hot reload**: Hot reload de .NET no tan rápido como HMR de Vite

---

## Alternativas Consideradas

### Alternativa 1: Blazor Server (No WebAssembly)

**Pros:**

- Descarga inicial más pequeña (sin runtime .NET en navegador)
- Carga de página inicial más rápida
- Código se ejecuta en servidor (debugging más fácil)

**Contras:**

- Requiere conexión persistente SignalR (stateful, no escala)
- Mayor latencia (cada interacción UI requiere round-trip al servidor)
- No puede trabajar offline
- Deployment más complejo

**Por qué se rechazó:** Preocupaciones de escalabilidad y latencia hacen WebAssembly mejor opción

### Alternativa 2: Solo React (Sin Blazor)

**Pros:**

- Tamaño de bundle más pequeño (~40KB vs 2MB)
- Carga inicial más rápida
- Ecosistema más grande de componentes
- Más desarrolladores familiarizados con React

**Contras:**

- Equipo necesita aprender JavaScript/TypeScript
- Sin compartir código con backend
- Sin seguridad de tipos en tiempo de compilación a través de frontera frontend-backend
- Cambio de contexto entre C# y JS

**Por qué se rechazó:** Queremos explorar full-stack C# (pero mantener React como alternativa para comparación)

### Alternativa 3: Server-Side Rendering (SSR) con .NET

**Pros:**

- Excelente SEO (HTML pre-renderizado)
- First contentful paint rápido
- Progressive enhancement

**Contras:**

- Arquitectura más compleja
- Requiere infraestructura de servidor para rendering
- Excesivo para herramienta interna (SEO no necesario)

**Por qué se rechazó:** No necesario para herramienta interna de gestión de vacaciones

---

## Notas de Implementación

**Problema de Binding de Fecha:**

El binding de `<input type="date">` de Blazor requiere manejo especial:

```razor
<!-- ❌ INCORRECTO: Binding de string rompe binding bidireccional -->
<input type="date" @bind="selectedDay" />
@code {
    private string selectedDay = "";
}

<!-- ✅ CORRECTO: Binding de DateTime funciona apropiadamente -->
<input type="date" @bind="selectedDay" />
@code {
    private DateTime selectedDay = DateTime.Today;
}
```

**MIME Types de nginx:**

```nginx
# nginx.conf
http {
  types {
    application/wasm  wasm;
    application/octet-stream  dll;
  }

  # Cachear archivos framework .NET de forma inmutable
  location /_framework/ {
    add_header Cache-Control "public, max-age=31536000, immutable";
  }
}
```

**Dockerfile Multi-stage:**

```dockerfile
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["frontend-blazor/frontend-blazor.csproj", "frontend-blazor/"]
RUN dotnet restore "frontend-blazor/frontend-blazor.csproj"
COPY frontend-blazor/ ./frontend-blazor/
WORKDIR "/src/frontend-blazor"
RUN dotnet publish "frontend-blazor.csproj" -c Release -o /app/publish

# Stage 2: Servir con nginx
FROM nginx:alpine
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 80
```

**Ejemplo de Cliente API:**

```csharp
public class VacationApiClient
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;

    public VacationApiClient(HttpClient http, IConfiguration config)
    {
        _http = http;
        _baseUrl = config["ApiBaseUrl"] ?? "https://localhost:5000";
    }

    public async Task<ApiResponse> RequestDayAsync(string employeeId, string day, string deptIdHex)
    {
        var request = new { employeeId, day, deptIdHex };
        var response = await _http.PostAsJsonAsync($"{_baseUrl}/requests/day", request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ApiResponse>();
    }
}
```

**Cronograma:**

- Día 1: Configurar estructura de proyecto Blazor WebAssembly
- Día 2-3: Implementar página Worker (solicitar día/semana)
- Día 4: Implementar página HR (consultar asignaciones)
- Día 5-6: Implementar página Admin (stats, duplicados, auditoría)
- Día 7: Configurar nginx con MIME types apropiados y caché
- Día 8: Build multi-stage Docker e integración con backend

**Dependencias:**

- [ADR-028](028-react-frontend-shared.md) - React como frontend alternativo
- [ADR-003](003-api-contract-design.md) - Contratos API para comunicación frontend-backend

---

## Decisiones Relacionadas

- [ADR-028](028-react-frontend-shared.md) - Frontend React como alternativa a Blazor
- [ADR-003](003-api-contract-design.md) - Diseño de contrato API
- [ADR-013](013-http3-support-dotnet.md) - Backend HTTP/3 al que Blazor llama

---

## Referencias

- [Documentación de Blazor WebAssembly](https://learn.microsoft.com/en-us/aspnet/core/blazor/hosting-models?view=aspnetcore-9.0#blazor-webassembly)
- [README de Frontend Blazor](../../piloto-Net/frontend-blazor/README.md)
- [Problema de Blazor Date Input Binding](https://github.com/dotnet/aspnetcore/issues/18047)
- [Configuración de MIME Types en nginx](https://nginx.org/en/docs/http/ngx_http_core_module.html#types)
