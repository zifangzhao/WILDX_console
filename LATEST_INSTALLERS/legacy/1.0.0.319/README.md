# WILD-X 1.0.0.319

[Download the Windows installer](https://raw.githubusercontent.com/zifangzhao/WILDX_console/main/LATEST_INSTALLERS/WILDX_console-Setup-1.0.0.319.exe) · [SHA-256](SHA256SUMS.txt)

**V3 rev1** includes a manually selected test image. Install the console and open **Advanced → Program New V3 Device**. The picker selects the fused HEX in the installation folder’s `Firmware\V3_NP2` directory. Keep its matching `package-receipt.json` in the same directory. [Programming guide](../ReleaseSources/1.0.0.319/v3-programming.md)

Recovery `C1097D41` handles HSLV on first boot and may reset the board once. USB `B5621D5C` and the SD/BLE app `1C4EA7DF` are included. The V3 image passed software checks only. Hardware checks remain pending for this image, including the P2 LED, SWD behavior and first-boot option reload. Installing the console does not flash a logger.

The V1, V1 Camera and V2 firmware and update catalog are unchanged from 1.0.0.317. V1 Camera40 still requires manual selection.

[Verification](../ReleaseSources/1.0.0.319/package-verification.json) · [Scope](../ReleaseSources/1.0.0.319/qualification.json) · [Previous installer](legacy/1.0.0.317/)
