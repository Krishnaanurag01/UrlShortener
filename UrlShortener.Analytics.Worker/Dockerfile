FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY UrlShortener.Analytics.Worker/*.csproj UrlShortener.Analytics.Worker/
COPY UrlShortener.Contracts/*.csproj UrlShortener.Contracts/

RUN dotnet restore UrlShortener.Analytics.Worker/UrlShortener.Analytics.Worker.csproj

COPY . .

RUN dotnet publish UrlShortener.Analytics.Worker/UrlShortener.Analytics.Worker.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "UrlShortener.Analytics.Worker.dll"]