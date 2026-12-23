# WILD-X 1.0.0.352

[Download the Windows installer](https://raw.githubusercontent.com/zifangzhao/WILDX_console/main/LATEST_INSTALLERS/WILDX_console-Setup-1.0.0.352.exe) · [SHA-256](SHA256SUMS.txt)

This release bundles V3 rev1 recovery `C1097D41`, USB `100C74F8` and SD/BLE APP `279E31AB`. Installing the Windows application leaves the logger firmware unchanged.

## Update a V3 rev1 logger

1. Stop recording, disconnect BLE and select the intended V3 in **USB Mode**.
2. Choose **Advanced → Check / update V3** and follow the USB DFU instructions. The console checks the MCU identity, backs up flash and compares the installed firmware with the bundle. For a blank V3 rev1, use **Program New V3 Device**.
3. Keep power connected through verification and restart. See the [V3 guide](../ReleaseSources/1.0.0.352/v3-programming.md) for BOOT0 and recovery instructions.

## SD card detection

On one V3 rev1, the older USB service reported zero capacity and no card ID with two cards. After updating USB and APP together, the 1 TB TeamGroup reached the USB Format confirmation in three of three attempts and a second card in one of one. The checks stopped at confirmation. Formatting erases the card. Use **List recordings** to inspect existing recordings.

Data Download keeps all tools visible. When card identification and capacity are both absent, WILD-X retries detection once and explains what is missing if it cannot safely offer Format. The included decoder also supports packed V3 SD recordings. Recording profiles depend on the installed firmware.

## Other devices

The standard V1, V2, V1 Camera and TeraSort runtime files match the previous general installer. FirstSync and the USB IMU grid remain enabled. The separate opt-in V1 packages remain available under [user test builds](../USER_TEST_BUILDS/).

[Verification](../ReleaseSources/1.0.0.352/package-verification.json) · [Qualification and limits](../ReleaseSources/1.0.0.352/qualification.json) · [Previous installer](legacy/1.0.0.342/)
