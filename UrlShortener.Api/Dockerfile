# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

# Copy project files
COPY UrlShortener.Api/*.csproj UrlShortener.Api/
COPY UrlShortener.Application/*.csproj UrlShortener.Application/
COPY UrlShortener.Domain/*.csproj UrlShortener.Domain/
COPY UrlShortener.Infrastructure/*.csproj UrlShortener.Infrastructure/
COPY UrlShortener.Contracts/*.csproj UrlShortener.Contracts/

# Restore dependencies
RUN dotnet restore UrlShortener.Api/UrlShortener.Api.csproj

# Copy source code
COPY . .

# Publish the application
RUN dotnet publish UrlShortener.Api/UrlShortener.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "UrlShortener.Api.dll"]