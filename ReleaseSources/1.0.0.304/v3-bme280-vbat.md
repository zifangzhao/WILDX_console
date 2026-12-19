# V3 environmental readings in analogin.dat

Use this layout only when the recording's root `analogin_encoding.txt` contains
`vbat_mux=V3_BME280_VBAT_MUX_V1`. Older exports keep their existing meaning.
Read the signed little-endian int16 at byte `32 * row + 20` in the root
`analogin.dat`. This is word 11 of each 16-word row at 1,250 Hz.

| Zero-based file row modulo 6 | Meaning | Decode a valid code |
| --- | --- | --- |
| 0 or 3 | Original battery slot | Keep the original code |
| 1 | Pressure | Multiply by 10 for Pa |
| 2 or 5 | BME280 temperature | Divide by 100 for °C |
| 4 | Relative humidity | Divide by 100 for %RH |

Check for `-32768` before scaling. It means unavailable. Both battery slots
remain untouched even when no battery measurement exists. Phase starts at
file row 0 and continues across file segments. The separate PB0 ADC stream,
neural data, PC time words and IMU validity masks keep their existing formats.

## How values are selected

The console uses the existing full-UID V3 list in `NpConnectorLabels`.
USB uses the recording device UID. SD requires the saved, sealed first-sync
sector with matching family, session, AP rate and mask. An unknown UID or a
legacy recording without that evidence keeps the original layout. A card
reader or another logger used for download cannot establish the original UID.

The writer reads saved SNS1 or SNS2 observations after the sensor files close.
It requires enabled and valid ENV, BME280 ID `0x60`, zero ENV error, a nonzero
sequence and usable source timing. It keeps the centidegree temperature and
rounds Pa and milli-percent RH half up to their output units. The original
sensor files keep their full precision.

Phase 1 selects a reading already available to that group. An update waits
for the next group. Invalidity retires the cached value immediately, and
republication of the same sequence cannot extend the 3,000 ms lifetime.
There is no backfill. Repeated codes represent the same sensor observation.
Use the native sensor archive for individual conversions.

| Output grid | Timing evidence |
| --- | --- |
| Held USB or SD | HAL publication and source milliseconds relative to the existing grid origin. This can be the first valid accelerometer/gyro tick. An unsynchronized origin stays unsynchronized. |
| Fine64 | The CRC-verified native ENV counter and publication counter, bounded against the NP STARTBYTE reference. Pre-origin and ambiguous samples are excluded. |
| Scheduled USB or SD16 | The verified first-slot interval, source window, jitter, segment slots and observed-row bit. The independent sensor archive supplies Fine64 timing when present. Ordinary publications use the NPAR whole-millisecond bracket. |

Scheduled rows without timing proof or an observed slot remain unavailable.
No host-arrival time substitutes for device timing. These times describe
cached observations, without measuring the physical sensor conversion phase.

The optional writer stages a local copy of the analog file in bounded chunks.
Allow up to one additional file of temporary space, about 144 MB per hour.
An output failure leaves the original grid in place and records a diagnostic
in `vbat_mux_error.txt` when possible. The console and SD exporter projects
both include `NP_V3_BME_MUX`. Standalone codec tests can still compile their
individual source subsets.
