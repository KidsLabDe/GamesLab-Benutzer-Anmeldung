# Matrix Registration System

A Blazor-based registration system with a "Matrix" theme that prints labels on a Brother QL printer using raw USB access (no CUPS required).

## 🛠️ Development Tools

To develop this **Blazor** application using **.NET 10**, ensure you have the following tools installed:

*   **[.NET 10 SDK](https://dotnet.microsoft.com/download)**
*   **IDE**:
    *   **[JetBrains Rider](https://www.jetbrains.com/rider/)** (Recommended, Cross-platform)
    *   **[Visual Studio](https://visualstudio.microsoft.com/)** (alternative for Windows users)
*   **Docker** (for containerized runs/deployment)

## 💻 Dev Setup

Printing now writes directly to the USB device file (`/dev/usb/lp0`) exposed by the Brother printer—no print server is needed.

1. Plug the Brother printer into the host and confirm it appears as `/dev/usb/lp0` (adjust the device mapping if your path differs).
2. Run the app via your IDE, or with Docker/Compose while passing the USB device through to the container.

## 🔐 USB Permissions Setup (Linux)

For Docker to access the USB printer, you need to configure host permissions. **Choose one approach:**

### Option A: Temporary Permissions (Quick Testing)
```bash
sudo chmod 666 /dev/usb/lp0
```
⚠️ *This resets on reboot or device reconnection.*

### Option B: Persistent udev Rule (Recommended for Production)
1. Find your printer's vendor ID:
   ```bash
   lsusb
   # Look for Brother printer, note the ID (e.g., "04f9:xxxx")
   ```

2. Create a udev rule:
   ```bash
   sudo nano /etc/udev/rules.d/99-brother-printer.rules
   ```

3. Add this line (replace `04f9` with your vendor ID):
   ```
   SUBSYSTEM=="usb", ATTRS{idVendor}=="04f9", MODE="0666"
   ```

4. Reload udev rules:
   ```bash
   sudo udevadm control --reload-rules
   sudo udevadm trigger
   ```

5. Reconnect the printer or reboot.

This ensures the device is automatically accessible whenever it's plugged in.

## ⚙️ Configuration

The application can be configured using environment variables. When using Docker Compose, these are mapped from `.env` variables as shown in the `compose.yaml` snippet below:

```yaml
environment:
  # Override via .env or environment to point at your scratch api service
  - ScratchApi__BaseUrl=${SCRATCH_API_BASEURL:-https://localhost:8080/}
  - ScratchApi__ApiKey=${SCRATCH_API_APIKEY:-}
  - Wled__IsEnabled=${WLED_ENABLED:-true}
  - Wled__IpAddress=${WLED_IP:-192.168.178.163}
  - Wled__SuccessPreset=${WLED_SUCCESS_PRESET:-2}
  - Wled__DefaultPreset=${WLED_DEFAULT_PRESET:-1}
  - Wled__DurationMs=${WLED_DURATION_MS:-1000}
```

| Variable (Internal) | .env Mapping | Description | Default |
| :--- | :--- | :--- | :--- |
| `ScratchApi__BaseUrl` | `SCRATCH_API_BASEURL` | The base URL of the Scratch API. | `https://localhost:8080/` |
| `ScratchApi__ApiKey` | `SCRATCH_API_APIKEY` | The API key for authenticating with the Scratch API. | (none) |
| `Wled__IsEnabled` | `WLED_ENABLED` | Whether to enable WLED integration. | `true` |
| `Wled__IpAddress` | `WLED_IP` | The IP address of the WLED device. | `192.168.178.163` |
| `Wled__SuccessPreset` | `WLED_SUCCESS_PRESET` | WLED preset ID for successful registration. | `2` |
| `Wled__DefaultPreset` | `WLED_DEFAULT_PRESET` | Default WLED preset ID. | `1` |
| `Wled__DurationMs` | `WLED_DURATION_MS` | Duration (ms) for the success visual feedback. | `1000` |

## 🚀 Production Publishing

The container is available at [GitHub Packages](https://github.com/KidsLabDe/GamesLab-Benutzer-Anmeldung/pkgs/container/gameslab-benutzer-anmeldung).

Single container workflow for raw USB printing (no additional services required):

**Run with docker**
```bash
docker run --rm \
    -p 8080:8080 \
    --device /dev/usb/lp0:/dev/usb/lp0:rwm \
    ghcr.io/kidslabde/gameslab-benutzer-anmeldung:master
```
*Note: The `:rwm` flag grants read, write, and mknod permissions to the device.*

**Build and run with docker compose**
```bash
docker compose up --build -d
```

The included `compose.yaml` maps `/dev/usb/lp0` into the container and publishes port `8080`. If your printer appears under a different device path, update the `devices` entry accordingly.

## 👨‍🏫 Mentor Mode (Guest Labels)

If you need to print a nameplate label without registering an account (e.g., for guests or mentors):

1.  Select any class.
2.  **Click 7 times** on the "SYSTEM ACCESS" header.
3.  The header will turn **blue with an underline** to indicate Mentor Mode is active.
4.  Enter the name and click "Anmelden".
5.  A nameplate label will be printed. No account will be registered and no emoji labels will be printed.

> **Note:** Mentor Mode is automatically deactivated after each successful label print.