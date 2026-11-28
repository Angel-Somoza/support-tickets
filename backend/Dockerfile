FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src
COPY Directory.Build.props ./
COPY src/Tickets.Api/Tickets.Api.csproj src/Tickets.Api/
COPY src/Tickets.Business/Tickets.Business.csproj src/Tickets.Business/
COPY src/Tickets.DataAccess/Tickets.DataAccess.csproj src/Tickets.DataAccess/
RUN dotnet restore src/Tickets.Api/Tickets.Api.csproj
COPY src/ src/
RUN dotnet publish src/Tickets.Api/Tickets.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app

COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080
USER app
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=20s --retries=5 \
    CMD curl -fsS http://localhost:8080/health || exit 1
ENTRYPOINT ["dotnet", "Tickets.Api.dll"]