# Estágio de Build - Alterado para 9.0-alpine
FROM mcr.microsoft.com/dotnet/sdk:9.0-alpine AS build
WORKDIR /src
COPY . .
RUN dotnet restore
RUN dotnet publish -c Release -o /app

# Estágio Final (Runtime) - Alterado para 9.0-alpine
FROM mcr.microsoft.com/dotnet/aspnet:9.0-alpine
WORKDIR /app
COPY --from=build /app .

# Ajuste de Performance para Containers Limitados (80MB)
ENV DOTNET_GCHeapHardLimit=0x4400000 
ENTRYPOINT ["dotnet", "RinhaSolo.dll"]