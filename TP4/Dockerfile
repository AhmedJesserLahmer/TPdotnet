FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_gcServer=0
COPY MovieRental/MovieRental.csproj MovieRental/
RUN dotnet restore MovieRental/MovieRental.csproj
COPY MovieRental/ MovieRental/
RUN dotnet publish MovieRental/MovieRental.csproj -c Release -o /app --no-restore -m:1 -p:UseSharedCompilation=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080 DOTNET_gcServer=0
EXPOSE 8080
ENTRYPOINT ["dotnet", "MovieRental.dll"]
