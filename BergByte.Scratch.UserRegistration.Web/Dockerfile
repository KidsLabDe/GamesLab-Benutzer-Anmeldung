FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID

WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["BergByte.Scratch.UserRegistration.Web/BergByte.Scratch.UserRegistration.Web.csproj", "BergByte.Scratch.UserRegistration.Web/"]
COPY ["BergByte.Scratch.UserRegistration.Core/BergByte.Scratch.UserRegistration.Core.csproj", "BergByte.Scratch.UserRegistration.Core/"]
RUN dotnet restore "BergByte.Scratch.UserRegistration.Web/BergByte.Scratch.UserRegistration.Web.csproj"
COPY . .
WORKDIR "/src/BergByte.Scratch.UserRegistration.Web"
RUN dotnet build "./BergByte.Scratch.UserRegistration.Web.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./BergByte.Scratch.UserRegistration.Web.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "BergByte.Scratch.UserRegistration.Web.dll"]
