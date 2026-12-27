
# I use a multi-stage build to separate compilation
# from the final application runtime.
#
# This reduces the final image size and avoids shipping
# unnecessary SDK and build tools into production.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# I copy project files before source code to allow
# Docker to cache NuGet dependency restoration.

COPY src/Claims.Api/Claims.Api.csproj src/Claims.Api/
COPY src/MyClaims.Contracts/MyClaims.Contracts.csproj src/MyClaims.Contracts/

RUN dotnet restore src/Claims.Api/Claims.Api.csproj

COPY . .

RUN dotnet publish src/Claims.Api/Claims.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# The final image contains only the ASP.NET Core runtime
# and the published application files.

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

# I run the application as a non-root user to reduce
# the security impact of a compromised container.

USER $APP_UID

ENTRYPOINT ["dotnet", "Claims.Api.dll"]
