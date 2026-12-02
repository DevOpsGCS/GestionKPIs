# Sistema de Gestión de KPIs (ASP.NET Core MVC). Se construye desde la raíz del repositorio:
#   docker build -t gestion-kpis .
# Configuración en producción (variables de entorno, nunca en el repositorio):
#   ConnectionStrings__GestionKPIs, AzureAd__TenantId, AzureAd__ClientId,
#   RutaBase (p. ej. /kpis) y Proxy__Habilitado=true detrás de Caddy.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/GestionKPIs.Web/GestionKPIs.Web.csproj src/GestionKPIs.Web/
RUN dotnet restore src/GestionKPIs.Web/GestionKPIs.Web.csproj
COPY src/GestionKPIs.Web/ src/GestionKPIs.Web/
RUN dotnet publish src/GestionKPIs.Web/GestionKPIs.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
# tzdata: zona horaria. fontconfig y DejaVu: fuentes que ClosedXML necesita para medir columnas en Excel.
RUN apt-get update \
 && apt-get install -y --no-install-recommends tzdata libfontconfig1 fonts-dejavu-core \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production
# Las llaves de las cookies se guardan en un volumen montado aquí, para que las sesiones sobrevivan a un reinicio.
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys && chown -R app:app /home/app/.aspnet
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "GestionKPIs.Web.dll"]
