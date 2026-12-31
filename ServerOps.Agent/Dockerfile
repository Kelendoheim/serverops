FROM mcr.microsoft.com/dotnet/runtime:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ServerOps.Agent/ServerOps.Agent.csproj", "ServerOps.Agent/"]
COPY ["ServerOps.Shared/ServerOps.Shared.csproj", "ServerOps.Shared/"]
RUN dotnet restore "ServerOps.Agent/ServerOps.Agent.csproj"
COPY . .
WORKDIR "/src/ServerOps.Agent"
RUN dotnet build "ServerOps.Agent.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ServerOps.Agent.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ServerOps.Agent.dll"]
