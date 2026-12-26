FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ERP.Api/ERP.Api.csproj ERP.Api/
COPY ERP.Application/ERP.Application.csproj ERP.Application/
COPY ERP.Domain/ERP.Domain.csproj ERP.Domain/
COPY ERP.Infrastructure/ERP.Infrastructure.csproj ERP.Infrastructure/
RUN dotnet restore ERP.Api/ERP.Api.csproj

COPY . .
RUN dotnet publish ERP.Api/ERP.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/App_Data/product-images \
    && chown -R "$APP_UID:$APP_UID" /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=http://0.0.0.0:10000

EXPOSE 10000
USER $APP_UID
ENTRYPOINT ["dotnet", "ERP.Api.dll"]
