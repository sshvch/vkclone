FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/Shared/Common/Common.csproj backend/Shared/Common/
COPY backend/Shared/Auth/Auth.csproj backend/Shared/Auth/
COPY backend/auth/auth-service.csproj backend/auth/
RUN dotnet restore backend/auth/auth-service.csproj

COPY backend/Shared backend/Shared
COPY backend/auth backend/auth
RUN dotnet publish backend/auth/auth-service.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl -fsS http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "auth-service.dll"]
