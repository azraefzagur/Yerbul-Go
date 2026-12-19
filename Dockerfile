# YerBulGo web application (Yerbul.Web). See deploy/README.md.
#
#   docker build -t yerbulgo-web .
#
# No appsettings.json with secrets is copied (.dockerignore excludes them):
# the image gets deploy/appsettings.container.json as its base settings and
# every secret comes from environment variables at run time.

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restore first so the package layer is cached between code changes.
COPY Yerbul.Domain/Yerbul.Domain.csproj Yerbul.Domain/
COPY Yerbul.Application/Yerbul.Application.csproj Yerbul.Application/
COPY Yerbul.Infrastructure/Yerbul.Infrastructure.csproj Yerbul.Infrastructure/
COPY Yerbul.Web/Yerbul.Web.csproj Yerbul.Web/
RUN dotnet restore Yerbul.Web/Yerbul.Web.csproj

COPY Yerbul.Domain/ Yerbul.Domain/
COPY Yerbul.Application/ Yerbul.Application/
COPY Yerbul.Infrastructure/ Yerbul.Infrastructure/
COPY Yerbul.Web/ Yerbul.Web/
RUN dotnet publish Yerbul.Web/Yerbul.Web.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
# curl is only used by the container health check.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
COPY deploy/appsettings.container.json ./appsettings.json

# Writable, persistent locations (mount volumes here):
#   App_Data/Keys    ASP.NET Core Data Protection keys (encrypted email links)
#   wwwroot/uploads  logos, menu and campaign images uploaded by businesses
RUN mkdir -p /app/App_Data/Keys /app/wwwroot/uploads \
    && chown -R "$APP_UID" /app/App_Data /app/wwwroot/uploads

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080
USER $APP_UID

HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
    CMD curl -fsS http://localhost:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "Yerbul.Web.dll"]
