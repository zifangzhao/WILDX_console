# WILD-X 1.0.0.368

[Download the Windows installer](WILDX_console-Setup-1.0.0.368.exe) · [SHA-256](SHA256SUMS.txt)

## Switching V1 USB profiles after Stop

For V1 NP 91k/91k boards, the optional **2 × 30 + 3 × 20 kHz USB + BLE/SD** full firmware is available in **Advanced → Firmware update**. Installation leaves device firmware unchanged.

Once Stop completes, choose **P1 + P2 at 30 kHz** or **all three at 20 kHz** in USB recording settings. Save and press Start once. The console handles the clock change and waits for the same logger to confirm the requested mode. No 15 kHz staging recording is needed. For more margin use two probes at 20 kHz or three at 15 kHz.

Use neural recording only, with camera, ADC, closed loop and the optional IMU grid off. USB and BLE/SD use one profile at a time. The firmware components had separate short bench tests. The direct switch and both saved USB captures passed offline tests. A live switch with the fused image remains unverified. [Firmware guide and test limits](../Firmware/V1/Dual30Trio20/README.md)

## Probe setup and recording files

Open **Probe configuration**. Hold the white sockets at the top and flip the board left to right for the back view. The P1, P2 and P3 buttons jump to each connector’s settings.

| Board | Front | Back | Full-width merged DAT order |
| --- | --- | --- | --- |
| V1 | P3 above P2 | P1 below SD | P1, P2, P3 |
| V2 and V3 rev1 | P1 left, P2 right | P3 beside SD | P2, P1, P3 |

USB and BLE/SD now use the printed connector names. For all three NP2 probes in one DAT, P2 occupies channels 0–383, P1 occupies 384–767 and P3 occupies 768–1151. Only enabled streams consume space. Check probe_info.json for the actual export. The stream index and inclusive channel ranges start at zero. A missing probe serial stays unknown. Older V2 screens used stream numbers. Keep existing files and calibration assignments in their original order.

## Bundled firmware

Installation leaves device firmware unchanged. The catalog retains V1 NP, V1 Camera, V2, V3 rev1 and the two prior optional V1 NP 91k/91k three-probe 20 kHz targets. The combined USB and BLE/SD target supports one path at a time. Use 15 kHz if needed. [V1 profile requirements and limitations](../Firmware/V1/Trio20/README.md)

For a new V3 rev1 board use **Advanced → Program New Device**. For an existing V3 use **Check / update V3** in Firmware update.

[Offline checks and limits](../ReleaseSources/1.0.0.368/qualification.json) · [Installer verification](../ReleaseSources/1.0.0.368/package-verification.json)
