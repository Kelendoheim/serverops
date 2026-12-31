FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ServerOps.Api/ServerOps.Api.csproj", "ServerOps.Api/"]
COPY ["ServerOps.Shared/ServerOps.Shared.csproj", "ServerOps.Shared/"]
RUN dotnet restore "ServerOps.Api/ServerOps.Api.csproj"
COPY . .
WORKDIR "/src/ServerOps.Api"
RUN dotnet build "ServerOps.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ServerOps.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ServerOps.Api.dll"]
