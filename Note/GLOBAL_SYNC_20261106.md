# Common-PC synchronization: first implementation

Development build **1.0.0.249**, based on published 1.0.0.248.

This development change keeps the existing single recording origin: the first
validated NP STARTBYTE, mapped to the logger's frozen hardware RTC. It does not
replace that origin with a PC arrival timestamp.

## Implemented

- Supported V1/V2 hardware-RTC setup, over USB and BLE, uses the same `NpHostClock`
  coordinate as NP/GPIO clock observations. Previously each RTC calibration took
  a separate `DateTime.UtcNow`/QPC anchor. A Windows clock adjustment between
  setups could therefore put devices on different PC coordinates.
- Saved `hardware_rtc_calibration` metadata includes that exact PC epoch, QPC
  origin, clock API and anchor bracket. The rounded anchor bracket plus one
  microsecond for coordinate rounding is included once in the committed PC
  uncertainty. Transport uncertainty and the firmware's 1 ms minimum remain.
  Completed setup observations retain raw request/reply bytes and PC send/receive
  brackets; at most eight initial and thirteen readback observations are stored.
- A read-only comparison of two recording starts reuses the existing strict
  canonical/PC-evidence validator. It reports the difference interval
  `[B.lower - A.upper, B.upper - A.lower]` only for validated mappings sharing
  the same evidenced PC epoch. It cannot qualify an absent/mismatched clock.

RTC calibration still occurs before preparation/recording. The command count,
single-COMMIT rule, cancellation, legacy fallback and capture paths are unchanged.
There is no added polling, allocation or clock adjustment in the NP/IMU path.
Network-to-UTC correction remains separate.

## What the numbers mean

The approximately 109–121 microsecond **local RTC-to-NP intervals** in earlier
device tests are unchanged evidence, not new measurements. They do not establish
cross-device or PC accuracy. For example, the existing V1 result declared
2.224 ms USB and 22.491 ms BLE PC-calibration uncertainty despite its 109 us local
interval. A QPC/file-time anchor bracket also does not measure Windows' UTC error.

The comparison describes the two first digital NP positions under their saved
PC mappings. It does not qualify full-recording drift, physical ADC/filter delay,
camera/audio conversion phase, or simultaneous GPIO edges. Shared anchor terms
are not cancelled to claim extra precision. Different GUI processes currently
have distinct epochs and are deliberately not automatically combined.

Current modern USB firmware/host paths do not supply periodic same-domain
high-resolution queries during capture. V2's active NPTQ producer is HAL-ms based;
the modern host path suppresses those legacy active queries. BLE already has
low-priority, read-only fine observations. A later precision increment needs
source-bound periodic USB fine observations, complete BLE journal custody and a
paired hardware experiment measuring offset/drift. It must preserve NP/IMU
priority and never recalibrate the RTC during recording.

## Development acceptance

The focused actual-source suite passes 379 RTC codec/calibration checks, 289
USB/BLE setup/cache/cancellation checks and 497 matcher/mailbox checks, plus setup
ordering guards. These use fake transports and do not qualify hardware accuracy.
New checks cover the common epoch in both transports/families, one-time anchor
uncertainty, rejected excessive/negative budgets and provenance after an
ambiguous COMMIT. Build/comparison receipts are retained under
`_artifacts/global_sync_20261106`.

The read-only comparison passes 39 focused checks and a smoke test using the
actual 249 executable with modeled V1/V2 recordings. All 24 input file hashes
were preserved. The application compiled once, with 208 stable inputs and the
unchanged checked SD-export SDK. These are software checks, not measured device
offsets or a new recording/endurance qualification.

This is a host-only development increment. Firmware and the published installer
are unchanged. Matched device measurements remain necessary before claiming
improved global accuracy.

## Compare existing recording starts

Run the updated tool with the matching development executable. This reads the
two recordings and writes one derived report outside them:

```powershell
./Tools/Correct-RecordingTime.ps1 -Folder 'D:/data/recording_A' `
  -CompareStartFolder 'D:/data/recording_B' `
  -ConsoleExecutable 'path/to/WILDX_console.exe' `
  -OutputDirectory 'D:/analysis/start-comparison'
```

Omit `-OutputDirectory` for JSON on stdout. The output folder must be outside both
recordings, and an existing comparison file is not overwritten. A legacy or
different-process recording returns `unavailable`; its original data remains
usable and is not modified.
