FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# önce csproj dosyaları: paket restore katmanı cache'lensin
COPY CustomerImport.slnx ./
COPY src/CustomerImport.Domain/*.csproj src/CustomerImport.Domain/
COPY src/CustomerImport.Application/*.csproj src/CustomerImport.Application/
COPY src/CustomerImport.Infrastructure/*.csproj src/CustomerImport.Infrastructure/
COPY src/CustomerImport.Api/*.csproj src/CustomerImport.Api/
RUN dotnet restore src/CustomerImport.Api

COPY src/ src/
RUN dotnet publish src/CustomerImport.Api -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "CustomerImport.Api.dll"]