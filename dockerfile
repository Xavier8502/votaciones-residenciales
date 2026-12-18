
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar solución y proyectos
COPY . .

# Restaurar dependencias
RUN dotnet restore src/API/VotacionesResidenciales.API.csproj

# Publicar API y dependencias
RUN dotnet publish src/API/VotacionesResidenciales.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

ENTRYPOINT ["dotnet", "VotacionesResidenciales.API.dll"]
