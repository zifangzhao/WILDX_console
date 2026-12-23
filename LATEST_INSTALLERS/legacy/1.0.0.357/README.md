# WILD-X 1.0.0.357

[Download the Windows installer](https://raw.githubusercontent.com/zifangzhao/WILDX_console/main/LATEST_INSTALLERS/WILDX_console-Setup-1.0.0.357.exe) · [SHA-256](SHA256SUMS.txt)

## V1 NP three-probe USB recording at 20 kHz

Installing the console leaves the logger unchanged. The standard V1 firmware remains the default.

1. For a **V1 NP 91k/91k** board only, open **Firmware update → Bundled firmware** and choose **V1 NP 91k/91k · 3 × 20 kHz USB only**. This is a full firmware update with APP 5BE9C7A6 and USB F4E62AF7. Confirm the correct device and keep power connected throughout the update.
2. In **USB Mode → Recording settings**, select **P1 + P2 + P3** and **20 kHz**. Leave camera, ADC and closed-loop off.
3. Check the accepted native rate in Capture activity or the recording settings saved with the session. Standard firmware can use **15 kHz**. You can also select 15 kHz directly.

Start checks the selected device and packed USB profile. A conflicting reply stops setup. The console keeps the shared rows in merged DAT files and saves extra complete rows at Stop separately.

A five-minute recording from one V1 was replayed with 6,002,215 shared AP rows and no detected gaps. A second, shorter replay checked the merged writer and Stop. These are software checks on saved recordings. The new installer has no live hardware or endurance test. The 20 kHz option applies only to neural USB recording.

[Earlier hardware results](../Firmware/V1/Trio20USB/README.md) · [Package verification](../ReleaseSources/1.0.0.357/package-verification.json) · [Checks and limitations](../ReleaseSources/1.0.0.357/qualification.json) · [Previous installer](legacy/1.0.0.356/)
