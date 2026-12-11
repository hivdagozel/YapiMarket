FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY src/YapiMarket.Domain/YapiMarket.Domain.csproj src/YapiMarket.Domain/
COPY src/YapiMarket.Application/YapiMarket.Application.csproj src/YapiMarket.Application/
COPY src/YapiMarket.Infrastructure/YapiMarket.Infrastructure.csproj src/YapiMarket.Infrastructure/
COPY src/YapiMarket.Web/YapiMarket.Web.csproj src/YapiMarket.Web/
RUN dotnet restore src/YapiMarket.Web/YapiMarket.Web.csproj
COPY src/ src/
RUN dotnet publish src/YapiMarket.Web/YapiMarket.Web.csproj --no-restore -c Release -o /publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_ENVIRONMENT=Production
COPY --from=build --chown=app:app /publish .
RUN mkdir -p /app/wwwroot/uploads/products && chown -R app:app /app/wwwroot/uploads
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "YapiMarket.Web.dll"]
