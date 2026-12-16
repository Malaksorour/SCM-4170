FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ServiceB/ServiceB.csproj ServiceB/
COPY ServiceB/Protos/ ServiceB/Protos/

RUN dotnet restore ServiceB/ServiceB.csproj

COPY . .
RUN dotnet publish ServiceB/ServiceB.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "ServiceB.dll"]
