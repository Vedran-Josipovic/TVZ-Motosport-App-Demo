FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/MotorsportPlatform.Api/MotorsportPlatform.Api.csproj ./src/MotorsportPlatform.Api/

RUN dotnet restore ./src/MotorsportPlatform.Api/MotorsportPlatform.Api.csproj

COPY . .

RUN dotnet publish src/MotorsportPlatform.Api/MotorsportPlatform.Api.csproj \
    -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 5000

ENTRYPOINT ["dotnet", "MotorsportPlatform.Api.dll"]
