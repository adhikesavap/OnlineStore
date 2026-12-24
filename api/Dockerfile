FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# The packages only change when the project file does, so Docker can reuse this step.
COPY src/OnlineStore.Api/OnlineStore.Api.csproj src/OnlineStore.Api/
RUN dotnet restore src/OnlineStore.Api

COPY src src
RUN dotnet publish src/OnlineStore.Api --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# An ordinary user that comes with the image, so the app doesn't run as root.
USER $APP_UID
ENTRYPOINT ["dotnet", "OnlineStore.Api.dll"]
