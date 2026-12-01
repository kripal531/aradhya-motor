# Single container: builds the React site and serves it from the ASP.NET Core API.

# ---- 1. React build ----
FROM node:22-alpine AS web
WORKDIR /src/frontend
COPY frontend/package*.json ./
RUN npm ci
COPY frontend/ ./
RUN npx vite build --outDir /out/wwwroot --emptyOutDir

# ---- 2. API build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY backend/AradhyaMotor.Api/AradhyaMotor.Api.csproj backend/AradhyaMotor.Api/
RUN dotnet restore backend/AradhyaMotor.Api/AradhyaMotor.Api.csproj
COPY backend/AradhyaMotor.Api/ backend/AradhyaMotor.Api/
RUN dotnet publish backend/AradhyaMotor.Api/AradhyaMotor.Api.csproj -c Release -o /app --no-restore

# ---- 3. Runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /out/wwwroot ./wwwroot
RUN mkdir -p /app/uploads /app/keys && chown -R $APP_UID /app/uploads /app/keys
USER $APP_UID

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTPS_PORT=443 \
    Storage__UploadsPath=/app/uploads \
    DataProtection__KeysPath=/app/keys

EXPOSE 10000
# Render provides the port in $PORT.
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-10000} exec dotnet AradhyaMotor.Api.dll"]
