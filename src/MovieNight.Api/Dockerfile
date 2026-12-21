FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["src/MovieNight.Core/", "src/MovieNight.Core/"]
COPY ["src/MovieNight.Api/", "src/MovieNight.Api/"]

RUN dotnet restore src/MovieNight.Api/MovieNight.Api.csproj
RUN dotnet publish src/MovieNight.Api/MovieNight.Api.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Docker
ENV ASPNETCORE_URLS=http://+:8081
ENTRYPOINT ["dotnet", "MovieNight.Api.dll"]
