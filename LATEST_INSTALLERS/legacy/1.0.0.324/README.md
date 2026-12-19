# WILD-X 1.0.0.324

[Download the Windows installer](https://raw.githubusercontent.com/zifangzhao/WILDX_console/main/LATEST_INSTALLERS/WILDX_console-Setup-1.0.0.324.exe) · [SHA-256](SHA256SUMS.txt)

**V3 rev1** refreshes detected P1, P2 and P3 connectors about once a second when USB is idle. Auto checks the probe selection again before setup and Start. Manual choices stay in place.

The bundled V3 test image includes recovery `C1097D41`, USB `D97BB563` with idle probe detection and IMU restart recovery, and SD/BLE app `C073756A`. The image passed software checks only. Hardware verification is pending.

Installing the console leaves the logger unchanged. To program a confirmed V3 rev1 board, open **Advanced → Program New V3 Device** and follow the [programming guide](../ReleaseSources/1.0.0.324/v3-programming.md). Keep the matching HEX, package receipt and checksums together.

The V1, V1 Camera and V2 firmware and automatic update catalog are unchanged from 1.0.0.319.

[Verification](../ReleaseSources/1.0.0.324/package-verification.json) · [Scope](../ReleaseSources/1.0.0.324/qualification.json) · [Previous installer](legacy/1.0.0.319/)
