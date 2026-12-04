# ---------- Build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/StudentManagementSystem/StudentManagementSystem.csproj src/StudentManagementSystem/
RUN dotnet restore src/StudentManagementSystem/StudentManagementSystem.csproj
COPY . .
RUN dotnet publish src/StudentManagementSystem/StudentManagementSystem.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---------- Run ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
# Render (and most hosts) provide the port in $PORT; default to 8080 locally
EXPOSE 8080
CMD ["sh", "-c", "dotnet StudentManagementSystem.dll --urls http://0.0.0.0:${PORT:-8080}"]
