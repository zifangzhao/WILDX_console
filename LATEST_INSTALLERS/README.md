# WILD-X 1.0.0.367

[Download the Windows installer](WILDX_console-Setup-1.0.0.367.exe) · [SHA-256](SHA256SUMS.txt)

## Probe setup and recording files

Open **Probe configuration**. Hold the white sockets at the top and flip the board left to right for the back view. The P1, P2 and P3 buttons jump to each connector’s settings.

| Board | Front | Back | Full-width merged DAT order |
| --- | --- | --- | --- |
| V1 | P3 above P2 | P1 below SD | P1, P2, P3 |
| V2 and V3 rev1 | P1 left, P2 right | P3 beside SD | P2, P1, P3 |

USB and BLE/SD now use the printed connector names. For all three NP2 probes in one DAT, P2 occupies channels 0–383, P1 occupies 384–767 and P3 occupies 768–1151. Only enabled streams consume space. Check probe_info.json for the actual export. The stream index and inclusive channel ranges start at zero. A missing probe serial stays unknown. Older V2 screens used stream numbers. Keep existing files and calibration assignments in their original order.

## Bundled firmware

Installation leaves device firmware unchanged. The catalog retains V1 NP, V1 Camera, V2, V3 rev1 and both optional V1 NP 91k/91k three-probe 20 kHz targets. The combined USB and BLE/SD target supports one path at a time. Use 15 kHz if needed. [V1 profile requirements and limitations](../Firmware/V1/Trio20/README.md)

For a new V3 rev1 board use **Advanced → Program New Device**. For an existing V3 use **Check / update V3** in Firmware update.

[Offline checks and limits](../ReleaseSources/1.0.0.367/qualification.json) · [Installer verification](../ReleaseSources/1.0.0.367/package-verification.json)
