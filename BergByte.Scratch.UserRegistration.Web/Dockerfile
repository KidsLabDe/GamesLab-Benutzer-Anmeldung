FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
# Switch to root to allow installing packages and accessing USB hardware
USER root

# Install CUPS, printer drivers, and USB utilities
RUN apt-get update && apt-get install -y \
    cups \
    cups-bsd \
    printer-driver-ptouch \
    usbutils \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
# Create a startup script (entrypoint.sh)
# This script starts the CUPS service, attempts to find and register the Brother printer,
# and then launches the main .NET application.
RUN echo '#!/bin/bash\n\
service cups start\n\
\n\
# Give CUPS a moment to start\n\
sleep 2\n\
\n\
# Attempt to find the Brother printer URI automatically\n\
# Matches lines like "direct usb://Brother/QL-560..."\n\
PRINTER_URI=$(lpinfo -v | grep -i "usb://Brother" | head -n 1 | awk "{print $2}")\n\
\n\
if [ -z "$PRINTER_URI" ]; then\n\
    echo "WARNING: No Brother USB printer found. Ensure the container is run with --device or --privileged."\n\
else\n\
    echo "Found printer at $PRINTER_URI"\n\
    # Register the printer named "Brother_QL-560" as expected by the C# code\n\
    # We use "-m everywhere" or try to find the specific ptouch driver\n\
    lpadmin -p Brother_QL-560 -E -v "$PRINTER_URI" -m everywhere\n\
    echo "Printer Brother_QL-560 configured."\n\
    \n\
    # Execute the command passed to the docker container (the dotnet app)\n\
    exec "$@"\n\
fi' > entrypoint.sh && chmod +x entrypoint.sh

USER $APP_UID
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["BergByte.Scratch.UserRegistration.Web/BergByte.Scratch.UserRegistration.Web.csproj", "BergByte.Scratch.UserRegistration.Web/"]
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

# Use the custom entrypoint script, passing the original command as arguments
ENTRYPOINT ["entrypoint.sh", "dotnet", "BergByte.Scratch.UserRegistration.Web.dll"]