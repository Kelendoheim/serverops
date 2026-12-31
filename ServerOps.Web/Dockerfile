FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ServerOps.Web/ServerOps.Web.csproj", "ServerOps.Web/"]
COPY ["ServerOps.Shared/ServerOps.Shared.csproj", "ServerOps.Shared/"]
RUN dotnet restore "ServerOps.Web/ServerOps.Web.csproj"
COPY . .
WORKDIR "/src/ServerOps.Web"
RUN dotnet build "ServerOps.Web.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ServerOps.Web.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ServerOps.Web.dll"]
