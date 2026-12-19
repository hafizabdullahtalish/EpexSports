FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/ApexSports/ApexSports.csproj src/ApexSports/
RUN dotnet restore src/ApexSports/ApexSports.csproj
COPY src/ApexSports/ src/ApexSports/
RUN dotnet publish src/ApexSports/ApexSports.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/wwwroot/uploads && chown -R $APP_UID /app
USER $APP_UID
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "ApexSports.dll"]
