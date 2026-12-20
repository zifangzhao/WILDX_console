# WILD-X 1.0.0.340 — V1 interrupted SD recovery

[Windows installer](WILDX_console-Setup-1.0.0.340.exe) · [Fused V1 NP HEX](../../Firmware/V1/V1_FUSED_BOOT_USB11646986_APP5BE9C7A6.hex) · [APP only](../../Firmware/V1/V1_APP5BE9C7A6.hex) · [SHA-256](SHA256SUMS.txt)

This opt-in installer uses the same Windows install directory as [general WILDX](../../LATEST_INSTALLERS/). Close WILDX before installing. It does not flash the logger. Use the general installer for FirstSync and USB IMU-grid acquisition; these features are not enabled in this build. Reinstall the general release to switch back.

## Download an interrupted recording

Select **Data Download → List recordings → Download selected**. No firmware update, format, repair click or invented footer is required for download. For recoverable V1 format-6 NP1 entries, the list estimates the duration (~). After export WILDX reports the duration of the shortest set of complete AP rows across selected probes. It stops at the first bad chunk. The recording stays **INCOMPLETE**. This does not restore samples lost in RAM or detect every possible payload bit error.

## Protect the next recording

For the V1 NP 91k/91k board select V1 (not Camera40) in the firmware window. **Full bundle: APP + USB + boot** contains APP 5BE9C7A6 and standard USB 11646986 and excludes retained configuration. Choose **APP only** to keep a different compatible USB service. This is not a USB NPADC or camera firmware update.

For a recording made with the new APP, return to SD/BLE mode with the same card and wait for a writable mount. A provable interrupted allocation stays protected while the next Start can use the recovered cursor. No download or format is needed. If BLE alone disconnected, check status first: the recorder may still be running. Preserve the card if the mount is read-only or fails.

One MCU reset with the card powered during P1 30 kHz + 200 kS/s ADC recording preserved 1,296 readable chunks. The following session finalized 512 chunks; the prior retained extents matched their hashes. The bench used USB 4F7B521A and the production command via SWD, not a radio test. WILDX replay exported 102,084 AP rows (3.4028 s), 8,506 LFP rows and 682,035 ADC samples. The packaged pair was not flashed or tested end to end. No battery or SD pull was tested.

[Package verification](manifest.json) · [V1 components](../../Firmware/V1/SDRecovery.json) · [Evidence and limits](../../Firmware/V1/SDRecovery-acceptance.json)
