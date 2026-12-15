# WILD-X 1.0.0.298 — V1 NP1 + ExtIO ADC

This opt-in V1 build adds one recording profile to the published .255 host. It does not replace the general release. It uses the same installation directory as the general release; close WILDX before updating. The installer does not flash the device.

1. Install [WILDX 1.0.0.298](WILDX_console-Setup-1.0.0.298.exe). In the firmware window select the correct V1 UID, then **V1 NP1 + ExtIO ADC (P1 30 kHz)**. Use the full bundle. The ordinary V1 and camera targets do not select these components. This is not for V2 or V1 Camera.
2. In USB Mode or BLE Mode, open **Recording settings**, select only **Probe 1**, select **30,000 Hz** and check **ExtIO ADC · 200 kS/s**. ADC is off by default. In BLE, select it again after reconnecting. Leave camera, closed-loop, exploration and preview off. Do not select the separate media microphone profile.
3. USB records to the PC. BLE sends control/status only: manual Start records to the V1 SD card. Confirm ADC running status; after Stop, download the session with this build. If factory trims are unavailable the BLE dialog explicitly offers nominal NP1 settings. Preserve raw counts; later correction cannot undo clipping.
4. Look for `adc.dat` and `adc_encoding.txt` beside the neural output. ExtIO is **one channel, PC4 / ADC1_IN13**, 200,000 samples/s. Read little-endian unsigned 16-bit words and shift right by two to recover 14-bit codes. It is not the 1,250 Hz held-value misc channel. Check the capture-status file for faults or incomplete exports before analysis.

[Fused boot + USB + APP HEX](../../Firmware/V1/V1_FUSED_BOOT_USB33D2B6D0_APP893AD2DE.hex) · [Component identities](../../Firmware/V1/NPADC.json) · [Package receipt](manifest.json) · [SHA-256](SHA256SUMS.txt)

## Evidence and limits

| Mode | Bench evidence with the exact component | WILDX .298 replay |
| --- | --- | --- |
| V1 USB service 33D2B6D0 | 300.004 seconds; 9,000,437 AP rows, 750,035 LFP rows; no detected continuity or decoding errors | 7,285,112,832 input bytes, 60,004,800 ADC words, ADC SHA-256 matched |
| BLE-controlled SD APP 893AD2DE | 300.186 seconds, 1,427 status checks, 9,013,720 AP rows, 751,142 LFP rows; no detected continuity or decoding errors | 114,432 committed chunks, 60,092,940 ADC words, ADC SHA-256 matched |

Both component tests ran separately on the same board. The corrected APP starts ADC after the warm-up DMA restart. The read-only replays checked the production USB parser and NAD1 block reader, including malformed-input tests. The controls test checked profile selection, NLD1 request bytes, refusal paths, and WILDX classification of the fused image. These are not a live installed-pair test, disk throughput test, arbitrary-duration guarantee, or proof of absolute NP/ADC phase, final tail coverage, analog accuracy or additional profiles. No firmware changes to V2, V1 Camera or the general V1 target.

[General installer](../../LATEST_INSTALLERS/README.md) · [USB regression](../../Tests/NpV1UsbAdcTests.cs) · [SD regression](../../Tests/NpV1SdAdcTests.cs) · [Controls](../../Tests/NpV1AdcControlsTests.cs)
