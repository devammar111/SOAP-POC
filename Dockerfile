FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/Accounting.Domain/*.csproj src/Accounting.Domain/
COPY src/Accounting.Application/*.csproj src/Accounting.Application/
COPY src/Accounting.Infrastructure/*.csproj src/Accounting.Infrastructure/
COPY src/Accounting.SoapApi/*.csproj src/Accounting.SoapApi/
RUN dotnet restore src/Accounting.SoapApi/Accounting.SoapApi.csproj
COPY src/ src/
RUN dotnet publish src/Accounting.SoapApi/Accounting.SoapApi.csproj -c Release --no-restore -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* && mkdir /app/logs && chown app:app /app/logs
COPY --from=build /publish/ ./
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Accounting.SoapApi.dll"]
