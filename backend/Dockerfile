FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/DevBoard.Api/DevBoard.Api.csproj backend/DevBoard.Api/
RUN dotnet restore backend/DevBoard.Api/DevBoard.Api.csproj

COPY backend/DevBoard.Api/ backend/DevBoard.Api/
WORKDIR /src/backend/DevBoard.Api
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

USER $APP_UID
ENTRYPOINT ["dotnet", "DevBoard.Api.dll"]
