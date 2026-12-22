# Program a V3 rev1 logger

This is a local test workflow for the WILD-X V3 rev1 production PCB with the STM32U5A5QJI6Q and local MCO. Recovery owns the main-domain HSLV setting on these boards. The console does not measure power, write option bytes or use ST-LINK. Only use the reviewed V3 assembly. The MCU identifier and the USB product name cannot establish the PCB wiring.

## Operator steps

1. Stop recording and disconnect BLE. Open **Advanced**. For a blank board, choose **Program New V3 Device**. For a running board, select the V3 in USB Mode and choose **Check / update V3**.
2. The console looks for `V3_BOOTC1097D41_USB100C74F8_APP279E31AB.hex` and its matching receipt in `Firmware/V3_NP2`. If the image is missing, select that package manually. Select the installed STM32CubeProgrammer CLI if requested.
3. For a blank device, connect only the intended V3 rev1. Hold BOOT0 high and reset or power on the board to enter USB DFU. If already in DFU, leave it connected. For an identified, stopped V3, allow the console to enter DFU when prompted.
4. WILD-X reads and rechecks the full UID, MCU package and flash size automatically. A blank chip cannot identify its PCB, so choose **Program** only for a V3 rev1. On an existing V3, WILD-X compares the flash backup to the bundle and skips programming if they match. Review any differences before choosing **Update**. A different build can be older. An unknown loader or ambiguous target blocks the operation.
5. Return BOOT0 low when prompted. Keep USB and power connected. The loader may reset once for first-start setup. If a verified board stays in recovery, WILD-X checks that the loader is idle and both images are valid before requesting USB streaming once. It waits for the same UID to return idle for two seconds. WILD-X saves a new identity in the local user's `WILDX_console/V3Connectors.txt` only after verified readback and reconnection.

Idle USB and BLE sessions can offer a firmware review once per reported APP and USB pair when the same V3 reports both images. Devices without the version query need **Check / update V3** to compare flash. The normal connection check never forces a device into DFU.

## New SD cards

In **Data Download**, select the USB device and choose **Format card** directly. All maintenance actions are visible. If the device reports no card identity and the separate download response also reports zero capacity, WILD-X requests a single fresh entry into USB download mode. The console requires the same device, a valid card ID, usable capacity and explicit confirmation before sending Format. The device rechecks the card before erasing the catalog. A persistent zero capacity means detection failed before the catalog could be checked. A PC card reader can reformat an existing recognized WILD-X card.

The initial one-second LED pulse is a lamp test. Only later per-port indicators reflect probe detection. The loader protects LEDs that share SWD pins, so some LEDs may stay dark. If using SWD for separate debugging, attach it before powering the board.

The console recognizes C1097D41, 2800D06A, DBCA35E8, 6D52D5AE, A7805C73 and D8E08EFB on existing V3 boards. It only accepts the new image for programming. V1/V2 catalog selection is unchanged.

## Recording settings

The console checks the V3 descriptor and full MCU UID over USB or BLE. Older firmware still uses the confirmed UID list. A discovery reply alone does not register a board for programming.

**Auto (detected probes)** follows the last complete scan. On firmware with idle discovery, Device health and Recording settings refresh about once per second while USB streaming mode is idle, including after a clean Stop. Earlier V3 firmware, download mode and BLE retain the boot scan. Move probes only with power off. Printed P1, P2 and P3 correspond to streams 2, 1 and 3 in existing files. IMRO, calibration and saved sample order keep their stream numbers.

The console rechecks Auto when saving settings, during setup and immediately before Start. If the scan is unavailable or the mask changes after setup, review the detected ports in Recording settings before trying again. Manual choices remain independent of idle scans.

USB Auto supports P1, P2, P1 + P2 and all three. Three probes at 30 kHz remain unavailable. BLE only applies an explicit supported SD profile when settings are saved. For instance, a single probe on P1 is USB-only. If Auto cannot use the complete scan, check the connections or select a supported combination manually.

At startup the logger can rename a factory radio to `WILDX_` followed by its six hexadecimal digits. Existing custom names stay unchanged. Select **Rename BLE device** only to set your own name.

## Verification boundary

The supported image has recovery C1097D41, USB 100C74F8 and SD/BLE APP 279E31AB. The HEX must match SHA-256 `DD58C070E76B63967EECE7FD34F7AAFB9593AB9085070FAC687450519087F418`. The console also checks the receipt hash.

Compared with the previous general release, USB and APP change together. The loader stays at C1097D41. WILD-X keeps the original contents of all addresses omitted from the HEX, including unused portions of pages being updated. After the firmware change, a V3 rev1 identified two SD cards that previously reported zero capacity. The checks stopped before erasing either card.

All three firmware components remove the PA13 pull-up when the SWD checks allow it. The debugger and original prototype exclusions remain in place. Physical P2 LED and SWD behavior still need bench confirmation.

The console verifies the full MCU UID independently of the shortened ROM serial, checks device 0x481, package 0x0B and 4 MiB flash, and backs up the entire flash. It rechecks identity and flash after operator review. Only changed firmware pages are programmed, preserving the configuration page at 0x0801C000 through 0x0801DFFF and all of bank 2. Full readback must match before exit. Logs and recovery copies are kept under `%LOCALAPPDATA%\WILDX_console\FirmwareOperations`.

A successful software simulation cannot establish hardware DFU access, option state or recording performance. The console checks flash and USB reconnection. It does not directly attest that the loader set HSLV. A device that cannot supply the required identity or readback stays unconfirmed.

Run `test_v3_programming.ps1` with `-ConsoleExecutable` and `-FusedHex` to exercise the actual console assembly with a simulated CubeProgrammer. Pass earlier HEX paths in `-PreviousFusedHex` to check which components change. The upgrade from 1.0.0.342 changes USB and APP while keeping the same loader. The optional `-PreviousLoaderFixture` accepts the verified 30,432-byte 6D52D5AE recovery body. The test does not open a transport.

