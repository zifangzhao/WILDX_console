# WILD-X 1.0.0.354

[Download the Windows installer](https://raw.githubusercontent.com/zifangzhao/WILDX_console/main/LATEST_INSTALLERS/WILDX_console-Setup-1.0.0.354.exe) · [SHA-256](SHA256SUMS.txt)

## USB recording settings

Select the probes and streams you need. WILD-X adjusts the AP sample rate and camera frame rate when necessary and shows the resulting rates before you save. Removing a stream or probe can restore the preferred rate in the dialog. With three probes on V2 or V3, a 30 kHz selection adjusts to 20 kHz.

- V2 and V3 support independent ADC and camera selection when the connected high-speed USB firmware provides the auxiliary interface.
- V1 requires mixed-stream USB firmware to record ADC alongside probes. SPI camera also requires ADC. Standard V1 USB 11646986 does not provide this feature.
- If no rate works with the chosen inputs, the dialog explains the conflict. Check the final rates before recording.

## Firmware

This installer includes the general V1, V2, V1 Camera and V3 rev1 firmware from 1.0.0.352. Installing the console leaves device firmware unchanged. The [V3 guide](../ReleaseSources/1.0.0.352/v3-programming.md) covers the bundled V3 rev1 image. The separate [V1 test packages](../USER_TEST_BUILDS/) remain opt-in.

## Verification

701 offline checks and six V1 capture replays passed. Replay checks cover continuity after synchronization. No new live hardware or endurance trials were performed for this build.

[Package verification](../ReleaseSources/1.0.0.354/package-verification.json) · [Checks and limitations](../ReleaseSources/1.0.0.354/qualification.json) · [Previous installer](legacy/1.0.0.352/)

