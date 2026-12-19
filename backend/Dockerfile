# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy solution, shared props, and project files first to leverage layer caching
COPY HealthHarmony.sln Directory.Build.props ./
COPY HealthHarmony.Addresses/HealthHarmony.Addresses.csproj HealthHarmony.Addresses/
COPY HealthHarmony.Auth/HealthHarmony.Auth.csproj HealthHarmony.Auth/
COPY HealthHarmony.Clinics/HealthHarmony.Clinics.csproj HealthHarmony.Clinics/
COPY HealthHarmony.Common/HealthHarmony.Common.csproj HealthHarmony.Common/
COPY HealthHarmony.Doctors/HealthHarmony.Doctors.csproj HealthHarmony.Doctors/
COPY HealthHarmony.Documents/HealthHarmony.Documents.csproj HealthHarmony.Documents/
COPY HealthHarmony.Models/HealthHarmony.Models.csproj HealthHarmony.Models/
COPY HealthHarmony.SQL/HealthHarmony.SQL.csproj HealthHarmony.SQL/
COPY HealthHarmony.SQLRepository/HealthHarmony.SQLRepository.csproj HealthHarmony.SQLRepository/
COPY HealthHarmony.Visits/HealthHarmony.Visits.csproj HealthHarmony.Visits/
COPY HealthHarmony.WebApi/HealthHarmony.WebApi.csproj HealthHarmony.WebApi/

RUN dotnet restore HealthHarmony.WebApi/HealthHarmony.WebApi.csproj

# Copy the remaining source code and publish
COPY . .
RUN dotnet publish HealthHarmony.WebApi/HealthHarmony.WebApi.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_ROLL_FORWARD=Major

COPY --from=build /app/publish .

USER app
EXPOSE 8080

ENTRYPOINT ["dotnet", "HealthHarmony.WebApi.dll"]
