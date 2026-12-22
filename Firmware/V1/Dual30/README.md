# V1 NP P1+P2 dual 30 kHz — opt-in firmware

Use [the fused HEX](V1_NP_FUSED_91k_APP3A6A06A6_USB13DB80C4.hex) on the **91k/91k V1 NP** variant only. Includes boot, USB 13DB80C4 and APP 3A6A06A6. Verify against SHA256SUMS.txt. Use SWD program and verify, no mass erase. The retained configuration page is excluded. Not V1 Camera or V2. The other two HEX files are components, not additional steps.

Requires a matching NP48 dual-capable WILDX console (tested decoder 1.0.0.347; not bundled here). Do not use the general .342 console for packed 30 kHz. Keep P1+P2 at 20 kHz if the PC or card cannot keep up. Change the rate when stopped; no automatic downshift.

One V1: USB 30 kHz for 60.25 s plus 6.50 s restart; BLE-started finite SD 30 kHz for 32.30 s. Both probes decoded with equal AP and LFP counts and no reported NP gaps, frame or counter errors. USB and BLE/SD 20 kHz passed for 6.50 and 8.07 s respectively. An unpaced offline USB 20 kHz replay overloaded the host; recorded-rate replay passed. No external ADC, camera or live preview. No IMU timing claim. Tested components separately, not the combined installation, a long-duration run or manual BLE Stop.
