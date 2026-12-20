# WILD-X 1.0.0.342

[Download the Windows installer](https://raw.githubusercontent.com/zifangzhao/WILDX_console/main/LATEST_INSTALLERS/WILDX_console-Setup-1.0.0.342.exe) · [SHA-256](SHA256SUMS.txt)

This release combines V1 interrupted download recovery and live TeraSort assembly monitoring. FirstSync and the USB IMU grid are enabled. Installing WILD-X leaves logger firmware unchanged.

## Recover an interrupted V1 recording

Choose **Data Download → List recordings → Download selected**. For recoverable V1 format-6 NP1 recordings, the PC exports the continuous data up to the first invalid chunk. The list shows an estimated duration. The export reports the decoded duration and keeps the recording marked **INCOMPLETE**. This requires no firmware update. Samples lost before being written cannot be restored.

Automatic recovery of the card allocation on a subsequent logger restart is a separate device feature. It requires the [opt-in V1 NP firmware with APP 5BE9C7A6](../USER_TEST_BUILDS/1.0.0.340-v1-recovery/). The general installer retains V1 NP APP 4A677F83 and USB 11646986. Switching to the opt-in Windows installer would disable FirstSync and USB IMU-grid support.

## Watch an assembly in 3D

1. In **USB Mode → TeraSort**, select the probe port and its pretrained model. Leave online discovery off to keep the unit identities stable.
2. Open **Assemblies → Load bank** and choose the matching JSON file. Check the probe, unit identities and sample rate before enabling **Use bank**. The bundled CPU worker can monitor an existing bank. **Fit from Phy** requires a separate TeraSort training environment with terasort.reactivation_fit, scikit-learn and threadpoolctl.
3. Select **Start sorter** and wait for the monitor to become ready before recording. Drag the 3D plot to rotate, scroll to zoom or choose a 2D plane. **Last alert** shows the trajectory leading up to a detection.
4. Use **Stop monitor** or **Stop sorter** independently of recording. Choose **Save events** before loading another bank or starting a new run.

Monitoring is optional and can drop data if the computer falls behind. Alerts indicate a match to a learned activity pattern. The three displayed principal components are a visualization. They do not establish the content of a memory. The monitor sends no stimulation commands.

## Validation and firmware

The same executable passed 100 read-only V1 recovery checks and reproduced the earlier 3D trajectories and alerts in three software replays. These checks cover recorded data and simulated transport. Physical-device operation, sustained timing and biological accuracy were not evaluated in this release check.

V2 retains USB 204B778C, APP C88F3B27 and recovery 6408DBB8. V1 Camera40 is unchanged. The manual V3 rev1 image still awaits hardware confirmation. [V2 validation](../ReleaseSources/1.0.0.342/v2-acceptance.json) · [V3 guide](../ReleaseSources/1.0.0.342/v3-programming.md)

[Verification](../ReleaseSources/1.0.0.342/package-verification.json) · [Qualification and limits](../ReleaseSources/1.0.0.342/qualification.json) · [Previous general installer](legacy/1.0.0.333/)
