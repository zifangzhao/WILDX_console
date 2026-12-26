# V1 NP 91k/91k — Dual30 + Trio20, USB and BLE/SD

Use **[V1_NP_FUSED_91k_APPCD0D765A_USBFC4CB431.hex](V1_NP_FUSED_91k_APPCD0D765A_USBFC4CB431.hex)** for manual full programming of matching V1 NP hardware. Verify against [SHA256SUMS.txt](SHA256SUMS.txt) and verify the programmed image. Do not mass erase. The retained configuration page is omitted. Boot/USB and APP files are components, not extra steps. This is not Camera40, V2, V3, or an automatic installer update.

**Neural only.** Use P1 + P2 at 30 kHz or P1 + P2 + P3 at 20 kHz. One mode at a time. Leave camera, external ADC, closed loop and the optional IMU grid off. Use high-speed USB and a fast local disk, or a suitable writable FS2 card with headroom above 40.96 MB/s. Card stalls can still interrupt a recording. Stop and confirm before changing profiles. Select P12 at 20 kHz or P123 at 15 kHz for additional margin. There is no automatic mid-recording rate change.

## Direct switching with WILD-X 1.0.0.368

1. For matching V1 NP 91k/91k hardware only, open **Advanced → Firmware update** and select **V1 NP 91k/91k · 2 × 30 + 3 × 20 kHz USB + BLE/SD** for a full update if needed. Installing the console alone leaves device firmware unchanged.
2. After Stop completes, open **USB Mode → Recording settings**. Choose P1 + P2 at 30 kHz or P1 + P2 + P3 at 20 kHz. Save and press **Start recording** once. Skip the 15 kHz staging step and dummy recording described for the older console below.
3. Keep the logger connected. On a clock change the console waits for the same logger to return. Going to three probes uses an idle P1 + P2 clock setting at 20 kHz. Recording begins only after confirmation of the requested packed mode. Check the displayed rate and probe count.

If verification fails, check the firmware target and USB connection before starting again. For more margin select P1 + P2 at 20 kHz or all three at 15 kHz. The streaming service cannot read back the firmware image CRC. The console checks the selected logger and the returned USB profile. Direct switching passed offline control tests and both recorded USB examples were replayed through the new writer. Live reconnection with the fused image still needs a bench test.

**USB selection with WILDX 1.0.0.367:** one packed family is advertised at a time. To enter packed 2 × 30 from another family, first run a short P1 + P2 15 kHz recording and Stop, then choose P1 + P2 30 kHz. To stage packed 3 × 20 using the trio profile, first run P1 + P2 + P3 15 kHz and Stop, then select all three at 20 kHz. The initial three-probe 7.5 kHz USB state also permits direct Trio20 selection. Check the actual acknowledged mask and rate. Do not assume merely editing preferences stages the device.

**BLE/SD:** select the desired profile normally. The high-rate tests used nominal counts with explicit consent on a Lexar Gold V60. Use matching calibration for calibrated values. No card format is required to switch profiles.


## Verification — 2026-12-26 UTC

The fused file combines the exact boot + USB FC4CB431 and APP CD0D765A from separate V1 hardware tests. Both use faster NP1 base-chain setup with readback and a normal-speed retry. The board was restored after testing. No second flash of the merged image, five-minute soak, installer update or mixed-media qualification is claimed.

| AP per probe | USB: shared AP / LFP rows per probe | BLE-controlled FS2: AP / LFP rows per probe |
|---|---:|---:|
| P1 + P2 at 30 kHz | 153,205 / 12,766 | 193,771 / 16,146 |
| All three at 20 kHz | 102,162 / 8,512 | 129,181 / 10,764 |
| P1 + P2 at 20 kHz | 102,111 / 8,508 | 131,071 / 10,922 |
| All three at 15 kHz | 76,579 / 6,381 | Selected and ready only; matching calibration unavailable |
| P1 + P2 at 15 kHz | 76,639 / 6,385 | Not retested |

USB (~5.1 s each): WILDX .367 capture API and decoder replay. All first AP counters matched within each test. No interior gaps or decoding errors found. Stop was not simultaneous: P1 had 79 additional AP rows at trio 20 kHz (3.95 ms), 44 at trio 15 kHz and 13 at dual 15 kHz. Counts above exclude extra tails and incomplete USB transfer fragments. Start admission took 1.721 s for Dual30 and 2.414 s for Trio20, excluding selection.

BLE/SD (~6.46–6.55 s each): full readback of each new extent, aligned starts, equal lengths and no reported counter gaps, frame errors, resyncs, skips or overflows. This checks the streams and control protocol, not every GUI sequence or card.
