# Multi-stage build for the Applications API. Build context is the src/ folder.
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restore against the layer cache first.
COPY WorkPac.Applications.sln ./
COPY Domain/*.csproj Domain/
COPY Application/*.csproj Application/
COPY Infrastructure/*.csproj Infrastructure/
COPY Api/*.csproj Api/
RUN dotnet restore Api/WorkPac.Applications.Api.csproj

COPY . .
RUN dotnet publish Api/WorkPac.Applications.Api.csproj -c Release -o /app /p:UseAppHost=false

# Chiseled, non-root runtime image.
FROM mcr.microsoft.com/dotnet/aspnet:9.0-noble-chiseled AS final
WORKDIR /app
COPY --from=build /app ./
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080
ENTRYPOINT ["dotnet", "WorkPac.Applications.Api.dll"]
