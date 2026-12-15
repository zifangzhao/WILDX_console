# V1 Camera40 only — 40 fps USB Stop fix

Select **V1 Camera40** explicitly. This is not the V1 NP default. The change is
in **USB 1.0.117-camera40-stop** (CRC 0FDC4738); programming the
unchanged APP alone does not install it. Only program an idle V1 camera board.

- [Fused camera HEX](V1_fused_bootloader_USB_SD_BLE_camera40_APP121_USB117_0FDC4738.hex): verified V1 recovery + USB camera service +
  the existing Camera40 APP. Use the supported fused/factory workflow, not the
  protected APP-only updater. Address 0x0801C000–0x0801DFFF is excluded; do
  not mass-erase. Saved settings are not migrated. Select 40 fps.
- [Camera APP only](V1_SD_BLE_app_only_v1.0.121-camera40-default-candidate_20261015T012531Z.hex): unchanged APP121 CRC 99BA4F27. Prior SD
  evidence is in [the archived camera notes](../legacy/V1Camera/APP121_USB83/source-validation.md).
- The component images in [components](components) are for service assembly,
  not selectable APP or full firmware. [Manifest and hashes](release.json).

Camera-only Stop waits for the outstanding frame's last USB packet before
acknowledging. A stalled transfer times out instead of claiming completion.
Cold startup drains a delayed sensor prime; the active camera uses only
the current training block for alignment. The linked DMA issues the SPI
clock stop after the last raster byte. A weak PG3 pull-down provides a defined
idle SDAT level in camera-only mode. An in-flight USB frame can finish even
when the next camera acquisition fails; errors remain visible.

## USB development evidence — 2026-12-15

WILDX 1.0.0.298 used its actual media controls and decoder on the connected V1.
The 60 s window following the first frame at 40 fps delivered 2,402
complete frames (384,320,000 bytes). The final index entry was complete and
the application reported recording_complete=True. Zero sequence gaps,
missed deadlines, drops, SPI/DMA errors or held images. The raw guard audit
and preview decoder covered all complete frames; 299 needed
realignment. [Run evidence](camera40-evidence.json).

The USB service was read back on hardware and tested with the bench's
existing APP; the assembled Camera40 fusion was not separately flashed.
No new BLE/SD, 50 fps, NP, long-duration or installer-pair claim.
