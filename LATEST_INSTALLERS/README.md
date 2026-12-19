# WILD-X 1.0.0.304

[Download the Windows installer](https://raw.githubusercontent.com/zifangzhao/WILDX_console/main/LATEST_INSTALLERS/WILDX_console-Setup-1.0.0.304.exe) · [SHA-256](SHA256SUMS.txt)

This console adds V3 physical port labels, BLE renaming over USB on supported firmware, and BME280 readings in the root analogin.dat for identified V3 recordings. See the [decoding guide](../ReleaseSources/1.0.0.304/v3-bme280-vbat.md). Existing files are unchanged. The installer includes the TeraSort CPU runtime.

The automatic V1 and V2 firmware catalog is unchanged from 1.0.0.255. The separate V1 Camera40 target uses [the published USB117 update](../Firmware/V1Camera/README.md) and requires manual selection. No V3 firmware is included.

This installer was verified by extraction and file hashes. The new V3 export passed offline checks. Live V3 recording and long-run Stop latency remain unverified.

[Verification](../ReleaseSources/1.0.0.304/package-verification.json) · [Scope](../ReleaseSources/1.0.0.304/qualification.json) · [Previous installer](legacy/1.0.0.255/)
