# Build from the spotfix-dotnet folder: docker build -f backend/src/SpotFix.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY Directory.Build.props Directory.Packages.props ./
COPY shared/ shared/
COPY backend/src/ backend/src/
RUN dotnet publish backend/src/SpotFix.Api -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir /photos && chown $APP_UID /photos
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "SpotFix.Api.dll"]
