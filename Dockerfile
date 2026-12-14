FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY simple-auctions/SimpleAuctions.csproj simple-auctions/
RUN dotnet restore simple-auctions/SimpleAuctions.csproj
COPY simple-auctions/ simple-auctions/
RUN dotnet publish --no-restore simple-auctions/SimpleAuctions.csproj -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish/ .
USER $APP_UID
CMD ["sh", "-c", "export ASPNETCORE_URLS=http://0.0.0.0:${PORT:-10000}; exec dotnet SimpleAuctions.dll"]
