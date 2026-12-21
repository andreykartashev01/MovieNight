FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["src/MovieNight.Core/", "src/MovieNight.Core/"]
COPY ["src/MovieNight.Web/", "src/MovieNight.Web/"]

RUN dotnet restore src/MovieNight.Web/MovieNight.Web.csproj
RUN dotnet publish src/MovieNight.Web/MovieNight.Web.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "MovieNight.Web.dll"]
