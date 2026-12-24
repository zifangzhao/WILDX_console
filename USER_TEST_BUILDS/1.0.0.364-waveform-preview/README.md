# WILD-X 1.0.0.364 USB waveform preview test

[Windows installer](WILDX_console-Setup-1.0.0.364.exe) · [Checksums](SHA256SUMS.txt) · [Package receipt](manifest.json)

Close WILD-X before installing. This opt-in build uses the usual Windows installation folder and replaces the installed console there. Run the [general installer](../../LATEST_INSTALLERS/) to switch back. The installer includes the same firmware as 1.0.0.361 and does not flash the logger. No device update is needed.

Open the live USB waveform preview with your usual probe settings. Start with the 0.50 s sweep. If it skips, note the time, sweep length, probe count, sample rate and whether the display skipped counter increased. Check the corresponding saved data separately.

The preview redraws only the changed portion of the sweep and holds 32,768 rows of the selected page. On the development PC, the median default redraw fell from 24.10 to 5.14 ms. A simulated 400 ms burst at 30 kHz skipped zero display rows, down from 3,808. All 132 synthetic frames matched a full redraw. The 50 ms view still needs a full redraw when every sample has changed.

These were offline display checks. Laptop performance, live recording and the installed pair remain unverified. The package uses the checked .364 executable and its companion SDK. The other 1,942 runtime files match the .361 release manifest.
