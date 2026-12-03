# WILD-X V2 storage test

**Software-checked user-test installer. Hardware validation is pending.**

WILD-X Console **1.0.0.294** and V2 APP **F3BA7F32** let you use BLE
**Mount catalog** and **Format card** directly after Stop reports **Completed**.

1. Install and open **WILD-X V2 Storage Test**. It has a separate install
   folder and Start menu shortcut.
2. With the stopped V2 logger visible over USB, open **Advanced → Firmware
   Update**. Select its exact UID, choose **Update APP file…**, and open
   `V2_APPF3BA7F32_COMPLETED_STORAGE_TEST.xenp` from the installed `Firmware\V2-Storage-Test` folder.
   The default install folder is `%LOCALAPPDATA%\WILDX_console_V2_Storage_Test`.
   Keep power connected until the updater confirms APP CRC `F3BA7F32`.
3. In **BLE Mode**, run a short recording and Stop. Once the recorder shows
   **Completed**, open **Recordings… → Mount catalog**. To test **Format card**
   from Completed, use a separate Start/Stop on a spare card you intend to
   erase. Format removes the catalog and makes its data eligible for overwrite.

The firmware update targets the V2 APP slot only. The console passed 170
software checks. The V2 firmware passed 87 stopped-storage
cases and 44 Start cases. USB Quick Format and recovery of existing incomplete
recordings are separate issues.

See `manifest.json` for the installer and firmware checksums.
