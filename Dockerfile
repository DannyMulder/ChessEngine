# --- Stap 1: bouwen met de .NET SDK ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Projectbestanden kopiëren
COPY ChessAPi/ChessAPi.csproj ChessAPi/
COPY ChessEngine/ChessEngine.csproj ChessEngine/

# Afhankelijkheden herstellen
RUN dotnet restore ChessAPi/ChessAPi.csproj

# Rest van de broncode kopiëren
COPY . .

# API publiceren
RUN dotnet publish ChessAPi/ChessAPi.csproj -c Release -o /app/publish --no-restore

# --- Stap 2: uitvoeren met ASP.NET Core runtime ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

COPY --from=build /app/publish .

# Coolify reverse proxy
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "ChessAPi.dll"]
