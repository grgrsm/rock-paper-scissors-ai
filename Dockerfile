# ---- build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY MoveGame.csproj .
RUN dotnet restore MoveGame.csproj
COPY . .
RUN dotnet publish MoveGame.csproj -c Release -o /app/publish --no-restore

# ---- runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Render sets PORT at runtime; Program.cs listens on it.
# ASPNETCORE_URLS is the fallback for running the image locally.
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "MoveGame.dll"]
