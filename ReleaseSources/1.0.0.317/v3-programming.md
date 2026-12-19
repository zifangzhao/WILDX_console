# Program a V3 rev1 logger

This is a software-checked test workflow for the WILD-X V3 rev1 production PCB with the STM32U5A5QJI6Q and local MCO. Recovery owns the main-domain HSLV setting on these boards. The console does not measure power, write option bytes or use ST-LINK. Only use the reviewed V3 assembly. The MCU identifier and the USB product name cannot establish the PCB wiring.

## Operator steps

1. Stop recording and disconnect BLE. In **Advanced**, choose **Program New V3 Device**. For a programmed board, select its registered V3 UID in USB Mode first. The same command is available in the firmware window for a recognized V3.
2. Select `V3_FUSED_BOOTDBCA35E8_USB34110BA4_APPB406ABBC.hex` from `Firmware/V3_NP2` inside the WILD-X installation folder. The default folder is `%LOCALAPPDATA%/WILDX_console/Firmware/V3_NP2`. Keep its matching `package-receipt.json` alongside it. If asked, select the installed STM32CubeProgrammer CLI.
3. For a blank board, connect just the intended V3. Assert BOOT0 and reset or power on to enter STM32 ROM USB DFU. For a running, identified V3 the console can request DFU through the idle USB service or recovery loader. No automatic retry follows an unsuccessful request.
4. Check the physical production board, full MCU UID and image identity before confirming. An unregistered board requires entering its full UID. Confirmation also records that board in the local user’s `WILDX_console/V3Connectors.txt` under Local AppData, so future USB and BLE sessions recognize its physical ports. An unknown resident loader blocks programming. Do not erase a device to bypass identification.
5. After flash verification, return BOOT0 low when prompted. Keep USB and power connected. The new loader may reset once while completing first-start setup. The console waits up to 60 seconds for the same UID to remain in an idle USB service for two seconds. If that check fails, inspect the recovery status and saved operation log. Do not assume setup completed.

The previous loader 6D52D5AE can be replaced. It cannot serve as the new image. A7805C73 and D8E08EFB are also recognized as resident V3 loaders. No V3 candidate is added to the V1/V2 catalog.

## Verification boundary

The supported image has recovery DBCA35E8, USB 34110BA4 and SD/BLE APP B406ABBC. Both the external HEX and its receipt are hash-pinned. The console verifies the full MCU UID independently of the shortened ROM serial, checks device 0x481, package 0x0B and 4 MiB flash, and backs up the entire flash. It rechecks identity and flash after operator review. Only changed firmware pages are programmed, preserving the configuration page at 0x0801C000 through 0x0801DFFF and all of bank 2. Full readback must match before exit. Logs and recovery copies are kept under `%LOCALAPPDATA%\WILDX_console\FirmwareOperations`.

A successful software simulation cannot establish hardware DFU access, option state or recording performance. The console checks flash and USB reconnection. It does not directly attest that the loader set HSLV. A device that cannot supply the required identity or readback stays unconfirmed.
