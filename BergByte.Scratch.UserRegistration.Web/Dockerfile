FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
RUN apt-get update && apt-get install -y \
    libfontconfig1 \
    fonts-dejavu \
    fonts-noto-color-emoji \
    && rm -rf /var/lib/apt/lists/*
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
ARG TARGETARCH
WORKDIR /app
COPY --from=publish /app/publish .

LABEL org.opencontainers.image.source="https://github.com/KidsLabDe/GamesLab-Benutzer-Anmeldung"
LABEL org.opencontainers.image.description="Ameldesystem für Tablets und PC auf der gameslab.kidslab.de Webseite"
LABEL org.opencontainers.image.licenses="MIT"
LABEL org.opencontainers.image.architecture=$TARGETARCH

ENTRYPOINT ["dotnet", "BergByte.Scratch.UserRegistration.Web.dll"]
