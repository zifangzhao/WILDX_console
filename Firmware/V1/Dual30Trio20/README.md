# V1 NP 91k/91k · 2 × 30 kHz and 3 × 20 kHz

Use WILD-X **1.0.0.376** with **[V1_NP_FUSED_91k_APP34C10DB9_USB5605AB1F.hex](V1_NP_FUSED_91k_APP34C10DB9_USB5605AB1F.hex)**. This optional full firmware contains APP 34C10DB9 and USB 5605AB1F. It applies only to V1 NP 91k/91k. Installing the console leaves logger firmware unchanged.

## Switching profiles

1. In **Advanced → Firmware update**, choose the V1 NP 91k/91k **2 × 30 + 3 × 20 kHz USB + BLE/SD** full update. Check the target and verify the flash. The image omits the retained configuration page. Never mass erase. The other two HEX files are components. [File checksums](SHA256SUMS.txt)
2. In either USB or BLE recording settings, select **P1 + P2 at 30 kHz** or **P1 + P2 + P3 at 20 kHz**. Leave camera, external ADC, closed loop and the optional IMU grid off. Native IMU snapshots are included. Use calibration matching the probes for calibrated values.
3. Save and start once. Wait for Stop or completion before switching directly to the other profile. Each profile gets its own recording. No interim 15 kHz capture, card format or manual power cycle is needed.
4. Leave USB connected through clock changes. When going to three probes the console first sets the idle two-probe clock to 20 kHz, then verifies the final profile on the same logger. If verification fails, check the firmware and USB connection. USB streaming confirms the active profile but cannot query the image CRC.

Use High Speed USB with a fast disk or an FS2 card with write headroom above 40.96 MB/s. Card stalls can still interrupt the stream. For more margin select two probes at 20 kHz or three at 15 kHz before recording.

## What changed

The host and firmware agree on a session ID before data starts. This avoids an extra status request at the last live probe block. USB Stop finishes a complete cycle across the selected probes. The console drains the remaining transfers and checks the device's final byte count before confirming Stop. The logger spaces out USB register accesses during capture and Stop, since the probe inputs share that bus. The dual 30 kHz USB profile uses the same sampling edge as the SD profile.

On SD, both profiles use buffered DMA transfers with time reserved for the neural stream. The logger keeps the IMU current during the existing wait for neural alignment.

## Hardware results · 2026-12-26 UTC

The exact fused image ran on one V1 with a Lexar Gold V60. Both paths followed the order below with one Start per recording. USB ran for 60 seconds after data arrived. Each BLE command started an 18,432-block SD recording that finished automatically. All three SD recordings were read back in full. The USB replay and SD export used the production decoders and DAT writers.

| Run | Profile | USB AP / LFP rows per probe | USB bytes drained at Stop | SD AP / LFP rows per probe | First SD accel/gyro and magnetometer ages |
|---|---|---:|---:|---:|---:|
| 1 | 2 × 30 kHz | 1,800,348 / 150,028 | 184,320 | 930,106 / 77,508 | 5 / 10 ms |
| 2 | 3 × 20 kHz | 1,200,206 / 100,016 | 95,232 | 620,070 / 51,672 | 4 / 4 ms |
| 3 | 2 × 30 kHz | 1,800,348 / 150,028 | 184,320 | 930,106 / 77,508 | 5 / 5 ms |

USB Stop totals matched the files with no partial transfer slots. Within each recording, all selected probes shared their first aligned AP counter and row counts. The checks found no missing AP or LFP rows, unpaired tails, internal counter gaps, skipped IMU updates or invalid IMU snapshots. All 55,296 SD snapshots were valid, starting at block zero. See [recording checks](../../../ReleaseSources/1.0.0.376/qualification.json).

The counts exclude initial synchronization bytes and incomplete neural rows at the edges. They do not establish uninterrupted acquisition between separate recordings, bit-for-bit analog accuracy, endurance, or manual Stop in continuous BLE mode. The bench used the recording APIs. The original firmware and settings were restored and earlier catalog entries were unchanged.

**Across probes**, compare the first superframe counters in the export before aligning separate files. In an earlier recording with this SD APP and a different USB build, P1 saved one additional leading AP sample at 20 kHz (50 µs). All three probes ended on the same AP counter. No sample was missing within those streams.

## Older console

**USB selection with WILDX 1.0.0.367:** one packed family is advertised at a time. To enter packed 2 × 30 from another family, first run a short P1 + P2 15 kHz recording and Stop, then choose P1 + P2 30 kHz. To stage packed 3 × 20 using the trio profile, first run P1 + P2 + P3 15 kHz and Stop, then select all three at 20 kHz. The initial three-probe 7.5 kHz USB state also permits direct Trio20 selection. Check the actual acknowledged mask and rate. Do not assume merely editing preferences stages the device.
