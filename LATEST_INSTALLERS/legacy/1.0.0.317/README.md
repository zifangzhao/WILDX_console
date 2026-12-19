# WILD-X 1.0.0.317

[Download the Windows installer](https://raw.githubusercontent.com/zifangzhao/WILDX_console/main/LATEST_INSTALLERS/WILDX_console-Setup-1.0.0.317.exe) · [SHA-256](SHA256SUMS.txt)

**V3 rev1** includes a manually selected test image. Install the console and open **Advanced → Program New V3 Device**. In the file picker, open the installation folder’s `Firmware\V3_NP2` directory and choose the fused HEX. Keep its matching `package-receipt.json` in the same directory. [Programming guide](../ReleaseSources/1.0.0.317/v3-programming.md)

Recovery `DBCA35E8` handles HSLV on first boot and may reset the board once. USB `34110BA4` and the SD/BLE app `B406ABBC` are included. The V3 image passed software checks only. The fused image and first-boot option reload still need hardware validation. Installing the console does not flash a logger.

The V1, V1 Camera and V2 firmware and update catalog are unchanged from 1.0.0.315. V1 Camera40 still requires manual selection.

[Verification](../ReleaseSources/1.0.0.317/package-verification.json) · [Scope](../ReleaseSources/1.0.0.317/qualification.json) · [Previous installer](legacy/1.0.0.315/)
