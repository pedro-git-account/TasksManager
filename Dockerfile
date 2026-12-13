# buildar

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/Tasks.Host/Tasks.Host.csproj -c Release -o /app/publish

# rodar

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/logs /home/app/.aspnet/DataProtection-Keys \
    && chown -R $APP_UID /app/logs /home/app/.aspnet
USER $APP_UID
ENTRYPOINT ["dotnet", "Tasks.Host.dll", "netcord"]