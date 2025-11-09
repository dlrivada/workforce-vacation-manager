# ADR-025: Blazor WebAssembly Frontend for piloto-Net

**Status:** Accepted

**Date:** 2025-01-25

**Deciders:** .NET Team Lead, Frontend Lead

**Technical Story:** Leveraging C# across full stack for piloto-Net implementation

---

## Context

The piloto-Net implementation (.NET 9 backend) needs a modern web frontend for vacation management. The team wants to explore full-stack C# development using Blazor WebAssembly.

Forces at play:

- **Code sharing**: Backend DTOs and validation logic could be shared with frontend
- **Type safety**: End-to-end type safety from database to UI
- **Team skills**: .NET team comfortable with C#, less so with JavaScript/TypeScript
- **Performance**: Initial bundle size vs runtime performance trade-offs
- **Ecosystem maturity**: Blazor WebAssembly is relatively new (2020 release)
- **Flexibility**: Need alternative frontend option (React) for comparison

Current situation:

- **piloto-NodeJs**: Uses React on port 5173
- **piloto-Net**: Needs frontend on port 5174
- **Requirement**: Support both Blazor and React for piloto-Net (Blazor preferred)

---

## Decision

Adopt Blazor WebAssembly as the PRIMARY frontend for piloto-Net, with React as an alternative:

**Blazor WebAssembly Stack:**

- **.NET 9 SDK**: Latest Blazor features and performance improvements
- **C# 13**: Shared language between frontend and backend
- **HttpClient**: Built-in HTTP client for API calls
- **Dependency Injection**: Same DI patterns as backend
- **Component Model**: Similar to React (components, parameters, lifecycle)

**Project Structure:**

```
frontend-blazor/
├── wwwroot/
│   ├── appsettings.json      # API URL configuration
│   └── index.html            # Entry point
├── Pages/
│   ├── Home.razor            # Landing page
│   ├── Worker.razor          # Request day/week
│   ├── HR.razor              # Query allocations
│   └── Admin.razor           # Stats, audit, duplicates
├── Shared/
│   ├── MainLayout.razor      # Layout wrapper
│   └── NavMenu.razor         # Navigation
├── Services/
│   └── VacationApiClient.cs  # API client
├── Models/                   # Shared DTOs from backend
└── Program.cs                # WebAssembly host
```

**Deployment (Multi-stage Docker):**

1. **Build stage**: Use `mcr.microsoft.com/dotnet/sdk:9.0` to compile Blazor app
2. **Publish**: Generate static files to `bin/Release/net9.0/publish/wwwroot`
3. **Serve stage**: Use `nginx:alpine` to serve static files
4. **nginx config**: Proper MIME types for `.wasm`, `.dll`, cache headers

**API Configuration:**

```json
// wwwroot/appsettings.json
{
  "ApiBaseUrl": "https://localhost:5000"
}
```

Loaded at runtime via `HttpClient.GetFromJsonAsync<AppConfig>("appsettings.json")`.

**Shared Code:**

- **DTOs**: `Models/DTOs.cs` copied from backend project
- **Validation**: FluentValidation rules can be shared
- **Type safety**: Changes to backend DTOs caught at compile time in frontend

---

## Consequences

### Positive Consequences

- **Full-stack C#**: Single language across entire stack reduces context switching
- **Code sharing**: DTOs, validation logic, and utility methods reusable
- **Type safety**: Compile-time checks prevent API contract mismatches
- **No JavaScript**: .NET team doesn't need to learn JS/TS ecosystem
- **Familiar patterns**: Same DI, async/await, LINQ as backend
- **Debugging**: Can debug C# in browser DevTools with source maps
- **Component model**: Razor components similar to React (easy to learn)

### Negative Consequences

- **Large bundle size**: ~2MB initial download (includes .NET runtime in WebAssembly)
- **Slower initial load**: Takes 2-5 seconds on first visit (mitigated by caching)
- **Browser compatibility**: Requires modern browsers with WebAssembly support
- **Limited ecosystem**: Fewer UI component libraries than React/Vue
- **SEO challenges**: Client-side rendering (not a concern for internal tools)
- **Build complexity**: Multi-stage Docker build required

### Neutral Consequences

- **Learning curve**: Blazor-specific concepts (RenderFragment, cascading parameters)
- **Debugging**: Browser debugging of C# is different from JavaScript debugging
- **Hot reload**: .NET hot reload not as fast as Vite HMR

---

## Alternatives Considered

### Alternative 1: Blazor Server (Not WebAssembly)

**Pros:**

- Smaller initial download (no .NET runtime in browser)
- Faster initial page load
- Code runs on server (easier debugging)

**Cons:**

- Requires persistent SignalR connection (stateful, doesn't scale)
- Higher latency (every UI interaction requires server round-trip)
- Can't work offline
- More complex deployment

**Why rejected:** Scalability and latency concerns make WebAssembly a better choice

### Alternative 2: React Only (No Blazor)

**Pros:**

- Smaller bundle size (~40KB vs 2MB)
- Faster initial load
- Larger ecosystem of components
- More developers familiar with React

**Cons:**

- Team needs to learn JavaScript/TypeScript
- No code sharing with backend
- No compile-time type safety across frontend-backend boundary
- Context switching between C# and JS

**Why rejected:** We want to explore full-stack C# (but keep React as alternative for comparison)

### Alternative 3: Server-Side Rendering (SSR) with .NET

**Pros:**

- Excellent SEO (pre-rendered HTML)
- Fast first contentful paint
- Progressive enhancement

**Cons:**

- More complex architecture
- Requires server infrastructure for rendering
- Overkill for internal tool (SEO not needed)

**Why rejected:** Not needed for internal vacation management tool

---

## Implementation Notes

**Date Binding Issue:**

Blazor `<input type="date">` binding requires special handling:

```razor
<!-- ❌ WRONG: String binding breaks two-way binding -->
<input type="date" @bind="selectedDay" />
@code {
    private string selectedDay = "";
}

<!-- ✅ CORRECT: DateTime binding works properly -->
<input type="date" @bind="selectedDay" />
@code {
    private DateTime selectedDay = DateTime.Today;
}
```

**nginx MIME Types:**

```nginx
# nginx.conf
http {
  types {
    application/wasm  wasm;
    application/octet-stream  dll;
  }

  # Cache .NET framework files immutably
  location /_framework/ {
    add_header Cache-Control "public, max-age=31536000, immutable";
  }
}
```

**Multi-stage Dockerfile:**

```dockerfile
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["frontend-blazor/frontend-blazor.csproj", "frontend-blazor/"]
RUN dotnet restore "frontend-blazor/frontend-blazor.csproj"
COPY frontend-blazor/ ./frontend-blazor/
WORKDIR "/src/frontend-blazor"
RUN dotnet publish "frontend-blazor.csproj" -c Release -o /app/publish

# Stage 2: Serve with nginx
FROM nginx:alpine
COPY --from=build /app/publish/wwwroot /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 80
```

**API Client Example:**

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

**Timeline:**

- Day 1: Set up Blazor WebAssembly project structure
- Day 2-3: Implement Worker page (request day/week)
- Day 4: Implement HR page (query allocations)
- Day 5-6: Implement Admin page (stats, duplicates, audit)
- Day 7: Configure nginx with proper MIME types and caching
- Day 8: Multi-stage Docker build and integration with backend

**Dependencies:**

- [ADR-028](028-react-frontend-shared.md) - React as alternative frontend
- [ADR-003](003-api-contract-design.md) - API contracts for frontend-backend communication

---

## Related Decisions

- [ADR-028](028-react-frontend-shared.md) - React frontend as alternative to Blazor
- [ADR-003](003-api-contract-design.md) - API contract design
- [ADR-013](013-http3-support-dotnet.md) - HTTP/3 backend Blazor calls into

---

## References

- [Blazor WebAssembly Documentation](https://learn.microsoft.com/en-us/aspnet/core/blazor/hosting-models?view=aspnetcore-9.0#blazor-webassembly)
- [Frontend Blazor README](../../piloto-Net/frontend-blazor/README.md)
- [Blazor Date Input Binding Issue](https://github.com/dotnet/aspnetcore/issues/18047)
- [nginx MIME Types Configuration](https://nginx.org/en/docs/http/ngx_http_core_module.html#types)
