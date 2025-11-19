# Matrix Registration System

A Blazor-based registration system with a "Matrix" theme that automatically prints labels via a Brother QL printer upon successful login.

## 🛠️ Development Tools

To develop this **Blazor** application using **.NET 10**, ensure you have the following tools installed:

*   **[.NET 10 SDK](https://dotnet.microsoft.com/download)**
*   **IDE**:
    *   **[JetBrains Rider](https://www.jetbrains.com/rider/)** (Recommended, Cross-platform)
    *   **[Visual Studio](https://visualstudio.microsoft.com/)** (Recommended for Windows users)
*   **Docker** (Required for the CUPS server and production deployment)

## 💻 Dev Setup

To run the application locally (e.g., via IDE) while connected to a printer server:

### Configuration (`appsettings.Development.json`)
The development configuration is set up to talk to a CUPS server running on the local machine (host) or exposed via Docker port forwarding.
```json
{
  "Cups": {
    "Uri": "http://localhost:631",
    "PrinterUri": "ipp://localhost:631/printers/Brother_QL-560"
  }
}
```
### CUPS Server Setup
You need a running CUPS instance to handle printing. The project includes a `cups` service in the Docker Compose definition which can be used for development:

1.  **Start the CUPS service:**
    ```bash
    docker compose up cups -d
    ```
2.  **Access CUPS:** Open `http://localhost:631`.
3.  **Manage Printers:** Ensure your Brother printer is connected via USB and properly configured in the CUPS interface.

*Note: If running Docker on Linux, ensure the container has permissions to access the USB devices.*

## 🚀 Production Publishing

For production, the application runs inside a container alongside the CUPS service, orchestrating communication via the internal Docker network.

### Docker Compose (`compose.yaml`)
The `compose.yaml` defines the relationship between the web app and the print server. It ensures the `cups` service has access to USB hardware.
```yaml
services:

  bergbyte.scratch.userregistration.web:
    depends_on:
      - cups

  cups:
    devices:
      - /dev/bus/usb:/dev/bus/usb
```
### Configuration (`appsettings.json`)
The production `appsettings.json` points to the internal Docker service name (`cups`) instead of `localhost`.
```json
{
  "Cups": {
    "Uri": "http://cups:631",
    "PrinterUri": "ipp://cups:631/printers/Brother_QL-560"
  }
}
```
### Deployment
To build and start the entire stack:
```bash
docker compose up --build -d
```