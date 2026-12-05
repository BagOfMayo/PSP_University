# 1 etapas: kompiliavimas su .NET SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Pricing.Domain/Pricing.Domain.csproj src/Pricing.Domain/
COPY src/Pricing.Application/Pricing.Application.csproj src/Pricing.Application/
COPY src/Pricing.Infrastructure/Pricing.Infrastructure.csproj src/Pricing.Infrastructure/
COPY src/Pricing.Api/Pricing.Api.csproj src/Pricing.Api/
RUN dotnet restore src/Pricing.Api/Pricing.Api.csproj

COPY src/ src/
RUN dotnet publish src/Pricing.Api/Pricing.Api.csproj -c Release -o /app/publish --no-restore

# 2 etapas: tik vykdymo aplinka (mažesnis vaizdas)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

RUN mkdir -p /data && chown $APP_UID /data
USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Pricing.Api.dll"]
