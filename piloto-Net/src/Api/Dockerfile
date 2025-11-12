FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /app

# Copiar y restaurar dependencias
COPY src/Api/Api.csproj .
RUN dotnet restore

# Copiar código fuente y compilar
COPY src/Api/ .
RUN dotnet publish -c Release -o out

# Runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS base
WORKDIR /app

# Instalar wget para health checks
RUN apt-get update && apt-get install -y wget && rm -rf /var/lib/apt/lists/*

# Variables de entorno para performance
ENV DOTNET_GCServer=1 \
    DOTNET_GCConcurrent=1 \
    DOTNET_GCRetainVM=1 \
    ASPNETCORE_URLS=http://+:8080 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

COPY --from=build /app/out .

# Copy api-specification.json from build context root
WORKDIR /
COPY api-specification.json ./api-specification.json

WORKDIR /app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Api.dll"]
