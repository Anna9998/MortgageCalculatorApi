FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["MortgageCalculatorApi/MortgageCalculatorApi.csproj", "./"]
RUN dotnet restore "./MortgageCalculatorApi.csproj"
COPY ["MortgageCalculatorApi/.", "./"]
WORKDIR "/src/."
RUN dotnet build "MortgageCalculatorApi.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "MortgageCalculatorApi.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "MortgageCalculatorApi.dll"]