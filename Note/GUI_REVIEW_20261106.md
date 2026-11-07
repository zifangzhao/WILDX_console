# GUI support and usability review

Reviewed the USB, BLE, Data Download and Advanced workflows against bundled
V1 APP4A677F83 / USB11646986, V2 APPC88F3B27 / USBE581FE41 and the separate
V1 Camera target APP99BA4F27 / USB82C6E21A. This is a software and source
review; it does not extend the existing hardware qualification to every
combination of rates, probes and optional features.

## Changes

- BLE keeps Read status, Start, Stop, Recording settings, NP Preview and
  Recordings together. More tools contains clock sync, calibration, mode
  switches and catalog recovery. Known active/draining states disable
  incompatible actions. V2 manual Start still delegates storage/profile
  acceptance to firmware; no new profile qualification gate was added.
- Data Download keeps source, destination, listing, selection and download
  together. Media/combined-DAT options remain visible. More tools contains
  playback/conversion, recovery and card maintenance. Download becomes
  available after a downloadable recording is checked. A different or absent
  source cannot reuse the previous listing.
- V1 and V2 share the firmware window. Bundled updates remain primary;
  manual files, programmer and recovery tools are collapsed. V1-only flash
  and abort commands disappear on V2. Full helper output stays in the log
  while the normal V2 status shows a short result.
- BLE recordings load once on opening on both families. A fresh V1 last-entry
  receipt supplies Complete, Incomplete or Failed; older entries without
  sufficient metadata say Unknown.
- USB action rows remeasure after wrapping settles, including narrow-window
  resizing. The SD-test dash legend and obsolete USB-format instructions
  were corrected. Preview cannot be opened without a selected USB device.

## Support boundaries

| GUI function | Current support and fallback |
|---|---|
| USB recording / BLE SD recording | V1/V2; firmware owns profile acceptance. Keep existing Start/Stop, continuity, restart and IMU evidence. |
| Probe configuration, identity, IMRO and calibration | Supported metadata is saved with sessions. Missing old-firmware SN/application receipts remain unknown; explicit factory-file selection is retained. |
| Neural preview and spectrum | USB V1/V2; BLE preview requires device support and compatible recording state. BLE V1 is LFP; V2 uses the existing limited preview channels/rate. Spectrum is optional and off by default. Closed-loop/preview coexistence remains unavailable. |
| Camera / microphone | Separate V1 Camera firmware; SD recording/export supported. USB media preview is V1 camera only. V2 live host media and live microphone preview are not claimed. Camera40fps evidence does not qualify every offered frame rate. |
| SD listing, recovery and download | Exact selected source retained. BLE file listing requires the corresponding firmware support; mount/format can remain available without a readable catalog. Incomplete readable data can be exported. |
| Delete Last / Format / catalog repair | Current V1/V2 support guarded by idle state, identity, fresh inspection, advertised capability and confirmation. Older firmware may lack individual operations. No unsupported operation falls back to formatting. |
| SD Info | Active query when advertised; older firmware retains partial/passive information. Unknown values are not zero or a pass. |
| USB transfer test | Existing bulk-transfer observer; V2 enters download mode automatically. It is not an electrical cable/CRC error measurement. |
| SD card test | USB logger test requires advertised matching APP/USB support; rates descend until a verified pass. Gap statistics remain unknown where unreported. Reader test measures the reader path, not logger recording support. |
| Firmware / USB modes | Shared exact-UID updater with family-specific bundles; normal mode switches remain outside firmware tools. Missing version reporting is not treated as proof of an outdated image. |
| Diagnostics / self-test | V2 powered self-test is conditional on the idle streaming service. Unsupported V1 powered self-test remains disabled. |
| GPIO / RTC / network time | Optional GPIO logger and session metadata retained. Local hardware RTC alignment and PC/network accuracy are separate; the10ms network target is not presented as guaranteed. |
| Explore / closed-loop / pre-arm | USB exploration retained. Closed-loop remains optional and profile-qualified; no new profiles enabled. Unqualified pre-arm remains disabled. |

## Acceptance

One app251 compilation captured the seven GUI deltas. Its source remained
stable, and delivered-assembly functional checks passed. A resizing check then
found an existing acquisition-row cutoff;251 was not accepted for delivery.
App252 failed to compile because its isolated workspace omitted generated
Windows BLE reference support. App253 restored the proven build context, but
remeasuring alone did not invalidate the cached table rows. App254 fixed the
leaf rows; app255 settles ancestor tables too and sizes the Advanced action
row automatically. These attempts retain separate version/build
receipts rather than relabelling failed candidates. Exact final build,
checks and rendered-window evidence are recorded under
`_artifacts/gui_review_20261106` and the isolated host build receipts.

Final app1.0.0.255 SHA256:
`82F8778A6A3225059EA1BF5C6253EDE637C08BCB41E7D8637A677FFCC7891573`.
All209 compiled inputs stayed stable. The checked SDK and the18 published
firmware runtime entries retain their original hashes.

| Final delivered-assembly regression | Passed checks |
|---|---:|
| UI readiness, legacy flags, active-operation guards and tool disclosure |47|
| BLE preview/framing/catalog/workflows |4541|
| Shared firmware window, UID/family selection and controls |24|
| Firmware image admission and DFU flow with an in-memory programmer |130640|
| Probe metadata, legacy/BLE lifecycle and window resizing/enlarged text |129|

The V1 storage-form initial-read/status change additionally passed25 focused
callback-model checks. No new physical-device claim is made. The firmware
model fixture now uses the catalog's declared full image and actual omitted
bytes rather than obsolete filename/tail assumptions. The older standalone
source-only BLE catalog fixture has unresolved dependency wiring; the actual
delivered-assembly catalog/workflow regression above passes.

Twenty-four final screenshots cover all four pages and the shared V1/V2
firmware window at1044/1420px widths and125% font/geometry simulation. No
visible buttons, checkboxes or labels exceeded their parent bounds. Native
small-window USB and enlarged-text Advanced renders were visually inspected.
This is not a physical monitor-DPI test. Final receipt:
`_artifacts/gui_review_20261106/validation.json`.

The SDK, firmware bytes, recording producers, decoders and storage mutation
transactions are unchanged. UI-only development acceptance reuses their
existing recording evidence; no hardware recording, flash, format, delete,
packaging or publication is part of this review.
