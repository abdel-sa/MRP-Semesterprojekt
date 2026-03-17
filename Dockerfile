# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project files
COPY ["Semesterprojekt/Semesterprojekt.csproj", "Semesterprojekt/"]
RUN dotnet restore "Semesterprojekt/Semesterprojekt.csproj"

# Copy all source code
COPY . .
WORKDIR "/src/Semesterprojekt"

# Build the application
RUN dotnet build "Semesterprojekt.csproj" -c Release -o /app/build

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "Semesterprojekt.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Expose port
EXPOSE 8080

# Copy published application
COPY --from=publish /app/publish .

# Set entrypoint
ENTRYPOINT ["dotnet", "Semesterprojekt.dll"]
