FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["SalesService/EC.SalesService/EC.SalesService/EC.SalesService.csproj", "SalesService/EC.SalesService/EC.SalesService/"]
RUN dotnet restore "./SalesService/EC.SalesService/EC.SalesService/EC.SalesService.csproj"
COPY ["SalesService/EC.SalesService/EC.SalesService/", "SalesService/EC.SalesService/EC.SalesService/"]
WORKDIR "/src/SalesService/EC.SalesService/EC.SalesService"
RUN dotnet build "./EC.SalesService.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./EC.SalesService.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "EC.SalesService.dll"]
