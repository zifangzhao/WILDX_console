# WILD-X 1.0.0.361

[Download the Windows installer](WILDX_console-Setup-1.0.0.361.exe) · [SHA-256](SHA256SUMS.txt)

## Three probes at 20 kHz on V1 NP 91k/91k

1. Open **Advanced → Firmware update** and select the matching V1 NP logger.
2. Choose **V1 NP 91k/91k · 3 × 20 kHz USB + BLE/SD** and confirm the full update only on matching hardware. Keep power connected throughout. Installation alone leaves logger firmware unchanged.
3. Select USB recording or BLE-controlled recording to a writable FS2 card. Choose P1 + P2 + P3 and 20 kHz in Recording settings. Check the accepted rate. Use **15 kHz** if 20 kHz is unavailable or more margin is needed.

Use one recording path at a time. This profile records packed neural data. Leave camera, microphone, ADC and closed-loop detection off. BLE/SD also requires the IMU grid off and sustained card performance above 39 MB/s. The standard V1 bundle remains the default. The earlier USB-only target, V1 Camera, V2 and V3 remain available.

The USB and SD components passed separate five-minute trials on the same V1. The combined image has been checked offline. It has not been tested as a pair on hardware. SD startup trimming and unequal USB Stop tails still apply.

## Console changes

The console remembers hardware choices for ambiguous V2/V3 devices on this PC. **Program New Device** stays visible for blank V3 rev1 boards. Use **Check / update V3** for an existing V3. Probe calibration supports a local folder. Lab calibration files are excluded.

[Component evidence](../Firmware/V1/Trio20/README.md) · [Console checks](../ReleaseSources/1.0.0.361/qualification.json) · [Installer verification](../ReleaseSources/1.0.0.361/package-verification.json)
