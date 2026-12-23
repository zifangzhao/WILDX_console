# V1 NP 91k/91k — packed USB 3 × 20 kHz (opt-in)

Use **[V1_NP_FUSED_91k_APP5BE9C7A6_USBF4E62AF7.hex](V1_NP_FUSED_91k_APP5BE9C7A6_USBF4E62AF7.hex)** on matching V1 NP hardware. Contains the tested bootloader, USB F4E62AF7 and unchanged SD/BLE APP 5BE9C7A6. Verify SHA256SUMS.txt. The retained configuration page is intentionally omitted; do not mass erase. The other HEX files are the same components separately, not additional installation steps.

**Console requirement:** use an NP48-capable WILDX build. The test used 1.0.0.353-v1-trio15 (EXE SHA-256 E21C08553A4278D898A415B6EA0B15659D5AB7868E3BF2A6687C0D3B9F16E340). The general .356 release does not offer this mode. This folder is a firmware-only option, not a general installer update.

USB Mode → P1 + P2 + P3 → 20,000 Hz, neural only. Require confirmed 7/20000 and packed wire 0x79 / 98 packets; check the actual selected rate after reconnect. Keep **15,000 Hz** as the regular three-probe fallback. No claim for three-probe 20 kHz BLE/SD, Dual30, Camera40, optional media or closed loop. This is not a replacement for those specialized bundles.

At startup firmware checks the first complete AP marker across the three probes before publishing the capture origin. A common shift is allowed only when the verified markers then agree. No per-probe retiming. The previous one-row mismatch was reproduced and corrected in software. Neither actual hardware start needed a shift.

2026-12-23: short Start/Stop and a fresh 300.103 s USB recording on one V1. Sustained 38.419 MB/s. Independent hardware-wire audit and WILDX parser/decoder replay agreed. All three probes started at AP counter 18915. P1: 6,002,293 AP / 500,190 LFP rows. P2 and P3 each: 6,002,215 AP / 500,183 LFP rows. No detected internal gaps, frame, counter or LFP-phase errors, missing AP/LFP rows or relocks. Stop left 19,456 bytes of an unfinished slot, excluded. Use the common 6,002,215 AP rows for joint analysis, not a claim of simultaneous last rows.

Firmware extracted from the verified installed combination, fused without reflash. The bench used WILDX USB APIs and offline decoding, not the installed GUI or live DAT writer. The 15 kHz path was preserved but not retested in this run. No guarantee for other hosts, accessories or longer sessions.
