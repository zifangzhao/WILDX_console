# WILD-X 1.0.0.376

[Download the Windows installer](WILDX_console-Setup-1.0.0.376.exe) · [SHA-256](SHA256SUMS.txt)

## Switching V1 profiles after Stop

This update addresses USB Stop data loss and IMU startup in BLE-controlled SD recordings. For V1 NP 91k/91k boards, choose **Advanced → Firmware update → 2 × 30 + 3 × 20 kHz USB + BLE/SD** for the full firmware update (APP 34C10DB9, USB 5605AB1F). Installing the console alone leaves device firmware unchanged.

Wait for Stop to complete, then choose **P1 + P2 at 30 kHz** or **P1 + P2 + P3 at 20 kHz** in recording settings. Save and press Start once. Keep the logger connected during any USB clock change. The console waits for the same logger to confirm the selected mode. For more margin use two probes at 20 kHz or three at 15 kHz.

Both switching directions were tested on V1 over USB and BLE/SD. One V1 NP board, three 60 s USB captures and three 31 s finite BLE/SD captures. Nominal neural data and native IMU only. Use High Speed USB and a compatible FS2 card with write headroom above 40.96 MB/s. Counts cover complete, aligned rows in each session. Startup alignment, partial neural rows and time between recordings are excluded. No continuous BLE Stop, media, closed-loop, scheduled IMU grid or endurance qualification. [Firmware guide and test limits](../Firmware/V1/Dual30Trio20/README.md)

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

[Bench checks and limits](../ReleaseSources/1.0.0.376/qualification.json) · [Installer verification](../ReleaseSources/1.0.0.376/package-verification.json)
