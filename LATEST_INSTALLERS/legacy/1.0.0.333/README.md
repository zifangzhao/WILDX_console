# WILD-X 1.0.0.333

[Download the Windows installer](https://raw.githubusercontent.com/zifangzhao/WILDX_console/main/LATEST_INSTALLERS/WILDX_console-Setup-1.0.0.333.exe) · [SHA-256](SHA256SUMS.txt)

**BLE Mode** filters out CE32, CE64, CE128, WILD32, WILD64 and WILD128. An unnamed service advertisement alone no longer adds a device.

**V2 USB** uses `204B778C` with APP `C88F3B27` and recovery `6408DBB8`. Select **Full bundle** for the SD initialization update. APP-only leaves USB unchanged. Installing the console does not flash a logger. [V2 validation and limits](../ReleaseSources/1.0.0.333/v2-acceptance.json)

**TeraSort 0.5.0** includes the standard CPU worker and the optional two-template receiver. The published [TeraSort revision](https://github.com/ayalab1/TeraSort/commit/79027b95da1fca5de16067b6f4f4fade698fd9eb) matches the 23 checked live source files. Experimental GPU discovery requires a separate CUDA environment.

V1 and V1 Camera40 retain their previous firmware. **V3 rev1** retains the manual, software-checked image with recovery `C1097D41`, USB `D97BB563` and APP `C073756A`. Hardware confirmation of this fused image remains pending. [V3 programming guide](../ReleaseSources/1.0.0.333/v3-programming.md)

[Verification](../ReleaseSources/1.0.0.333/package-verification.json) · [Scope](../ReleaseSources/1.0.0.333/qualification.json) · [Previous installer](legacy/1.0.0.331/)
