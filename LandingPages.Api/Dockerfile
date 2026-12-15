FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER app
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Build.props", "./"]
COPY ["LandingPages.Api/LandingPages.Api.csproj", "LandingPages.Api/"]
COPY ["LandingPages.Contracts/LandingPages.Contracts.csproj", "LandingPages.Contracts/"]
COPY ["LandingPages.Domain/LandingPages.Domain.csproj", "LandingPages.Domain/"]
COPY ["LandingPages.Infrastructure/LandingPages.Infrastructure.csproj", "LandingPages.Infrastructure/"]
COPY ["LandingPages.Application/LandingPages.Application.csproj", "LandingPages.Application/"]
COPY ["LandingPages.Persistence/LandingPages.Persistence.csproj", "LandingPages.Persistence/"]
RUN dotnet restore "./LandingPages.Api/LandingPages.Api.csproj"
COPY . .
WORKDIR "/src/LandingPages.Api"
RUN dotnet build "./LandingPages.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./LandingPages.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
USER root
RUN mkdir -p /app/Files /app/logs && chown -R app:app /app/Files /app/logs
USER app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "LandingPages.Api.dll"]
