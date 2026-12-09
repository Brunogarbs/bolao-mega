# Api .NET. Contexto: raiz do repositório (docker build -t bolao-api .).
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /app
COPY Directory.Build.props ./
COPY src/Bolao.Domain/Bolao.Domain.csproj src/Bolao.Domain/
COPY src/Bolao.Infra/Bolao.Infra.csproj src/Bolao.Infra/
COPY src/Bolao.Api/Bolao.Api.csproj src/Bolao.Api/
RUN dotnet restore src/Bolao.Api
COPY src src
RUN dotnet publish src/Bolao.Api -c Release -o /publicado --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /publicado .
# Usuário sem privilégios que já vem na imagem; a Api só escreve no banco.
USER $APP_UID
EXPOSE 8080
CMD ["dotnet", "Bolao.Api.dll"]
