FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY HepsiburadaOrderService.csproj ./
RUN dotnet restore HepsiburadaOrderService.csproj

COPY . .
RUN dotnet publish HepsiburadaOrderService.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .
USER app

ENTRYPOINT ["dotnet", "HepsiburadaOrderService.dll"]
