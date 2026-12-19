# Program a V3 rev1 logger

This is a local test workflow for the WILD-X V3 rev1 production PCB with the STM32U5A5QJI6Q and local MCO. Recovery owns the main-domain HSLV setting on these boards. The console does not measure power, write option bytes or use ST-LINK. Only use the reviewed V3 assembly. The MCU identifier and the USB product name cannot establish the PCB wiring.

## Operator steps

1. Stop recording and disconnect BLE. In **Advanced**, choose **Program New V3 Device**. For a programmed board, select its registered V3 UID in USB Mode first. The same command is available in the firmware window for a recognized V3.
2. Choose `V3_FUSED_BOOTC1097D41_USBB5621D5C_APP1C4EA7DF.hex`. The picker opens the console’s `Firmware/V3_NP2` directory when it contains that file. Otherwise, browse to the firmware project’s `LATEST_FIRMWARE/V3_NP2` folder. Keep the matching `package-receipt.json` alongside the HEX. If asked, select the installed STM32CubeProgrammer CLI.
3. For a blank board, connect just the intended V3. Assert BOOT0 and reset or power on to enter STM32 ROM USB DFU. For a running, identified V3 the console can request DFU through the idle USB service or recovery loader. No automatic retry follows an unsuccessful request.
4. Check the physical production board, full MCU UID and image identity before confirming. An unregistered board requires entering its full UID. Confirmation also records that board in the local user’s `WILDX_console/V3Connectors.txt` under Local AppData, so future USB and BLE sessions recognize its physical ports. An unknown resident loader blocks programming. Do not erase a device to bypass identification.
5. After flash verification, return BOOT0 low when prompted. Keep USB and power connected. The new loader may reset once while completing first-start setup. The console waits up to 60 seconds for the same UID to remain in an idle USB service for two seconds. If that check fails, inspect the recovery status and saved operation log. Do not assume setup completed.

The initial one-second LED pulse is a lamp test. Only later per-port indicators reflect probe detection. The loader protects LEDs that share SWD pins, so some LEDs may stay dark. If using SWD for separate debugging, attach it before powering the board.

Console 1.0.0.319 recognizes 2800D06A, DBCA35E8, 6D52D5AE, A7805C73 and D8E08EFB on existing V3 boards. It only accepts the new image for programming. V1/V2 catalog selection is unchanged.

## Verification boundary

The supported image has recovery C1097D41, USB B5621D5C and standby-only SD/BLE APP 1C4EA7DF. The HEX must match SHA-256 `B63CCDE5AE2D1ABF49E22942A56592FFE1403E124A9F9FA1F49FC492248BCEB1`. The console also checks the receipt hash.

All three firmware components remove the PA13 pull-up when the SWD checks allow it. The debugger and original prototype exclusions remain in place. Physical P2 LED and SWD behavior still need bench confirmation.

The console verifies the full MCU UID independently of the shortened ROM serial, checks device 0x481, package 0x0B and 4 MiB flash, and backs up the entire flash. It rechecks identity and flash after operator review. Only changed firmware pages are programmed, preserving the configuration page at 0x0801C000 through 0x0801DFFF and all of bank 2. Full readback must match before exit. Logs and recovery copies are kept under `%LOCALAPPDATA%\WILDX_console\FirmwareOperations`.

A successful software simulation cannot establish hardware DFU access, option state or recording performance. The console checks flash and USB reconnection. It does not directly attest that the loader set HSLV. A device that cannot supply the required identity or readback stays unconfirmed.

Run `test_v3_programming.ps1` with `-ConsoleExecutable` and `-FusedHex` to exercise the actual console assembly with a simulated CubeProgrammer. Pass the 1.0.0.317 and 1.0.0.318 HEX paths together in `-PreviousFusedHex` to verify all three components are updated from either image. The optional `-PreviousLoaderFixture` accepts the verified 30,432-byte 6D52D5AE recovery body. The test does not open a transport.

