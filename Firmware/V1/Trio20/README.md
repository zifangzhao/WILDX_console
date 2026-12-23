# V1 NP 91k/91k — 3 × 20 kHz, USB or BLE-controlled FS2

Select **[V1_NP_FUSED_91k_APP17894A66_USBF4E62AF7.hex](V1_NP_FUSED_91k_APP17894A66_USBF4E62AF7.hex)** for full programming on matching V1 NP hardware. The bootloader, USB service and SD/BLE application are in one file. Verify [SHA256SUMS.txt](SHA256SUMS.txt); program and verify without mass erase. The retained configuration page is omitted. Component files are not extra steps. Not a Camera40, V2 or V3 image.

Use a WILDX general release that explicitly lists the combined target. The .357 USB-only button and the separate Trio20SD package are different images. Select one mode at a time and confirm the actual profile after connecting:

- USB: P1 + P2 + P3 at 20,000 Hz, NP48 packed stream. Use a fast USB HS data path and disk.
- BLE/SD: writable FS2, P1 + P2 + P3 at 20,000 Hz, packed neural only, camera, ADC, IMU grid and closed loop off. WILDX checks the stopped firmware before Start. SD needs sustained headroom above 39 MB/s. Stop and confirm before switching modes.
- Keep **15,000 Hz** available in both modes for more margin. No automatic mid-recording rate switch. Check exported error counts; best-effort capture is not a guarantee against host or card stalls.

## Evidence and scope

Exact [USB component](../Trio20USB/README.md) and [BLE/SD component](../Trio20SD/README.md), no firmware rebuild. Same bench V1, separate tests:

| Path | Trial | Result |
|---|---|---|
| USB F4E62AF7 | 300.103 s | 6,002,215 common AP rows, no detected internal gaps or decoding errors. Unequal final tails; use the shared span. |
| FS2 APP 17894A66 | 300.347 s with BLE, Lexar Gold 256 GB V60 | 6,006,940 AP and 500,577 LFP rows per probe. Full readback and WILDX export agreed. No detected internal loss or decoding errors. Startup trims 536/538/542 bytes, first complete AP counter 67951 shared. WILDX conservatively marks lossless=False because startup timing is uncertified. |

Fusion verified address ownership, manifests, entry vectors, bounds and component identities. The combined image was not flashed or endurance-tested as a pair. No new 15 kHz, switching, other card or simultaneous media qualification. Nominal counts do not establish calibration.
