
# I maintain a separate Dockerfile for each microservice
# to support independent builds, deployments and scaling.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Restore dependencies before copying application source
# to benefit from Docker layer caching.

COPY src/Policy.Api/Policy.Api.csproj src/Policy.Api/
COPY src/MyClaims.Contracts/MyClaims.Contracts.csproj src/MyClaims.Contracts/

RUN dotnet restore src/Policy.Api/Policy.Api.csproj

COPY . .

RUN dotnet publish src/Policy.Api/Policy.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Use a runtime-only image to reduce image size
# and avoid including unnecessary build tools.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "Policy.Api.dll"]
