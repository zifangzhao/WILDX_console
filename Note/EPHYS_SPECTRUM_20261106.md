# Live ephys spectrum — development 1.0.0.250

Enable **Spectrum** in USB NP Preview or either BLE ephys preview. USB offers a
channel selector for the current 64-channel page. BLE uses the first selected
trace; its existing channel selectors choose the spectrum source. The optional
panel starts off. The frequency box sets the displayed upper frequency, limited
by the actual sample rate's Nyquist frequency.

The plot is a mean-removed, Hann-windowed, one-sided power spectral density in
**dB relative to one count squared per Hz**. It uses calibrated/display-filtered
preview samples where that path supplies them, independently of waveform gain.
FFT history is approximately one to two seconds at the supported rates, with up
to two updates per second. The largest transform is 32,768 points. Definition and
normalization follow the [periodogram density convention](https://docs.scipy.org/doc/scipy/reference/generated/scipy.signal.periodogram.html).

Rate, channel/session changes, invalid samples and source-tick gaps reset history;
the panel waits for a contiguous window instead of padding missing observations.
V1 BLE uses its actual LFP rate (500–625 Hz depending on profile). V2 filtered BLE
preview remains a 500 Hz stream with a useful 0–200 Hz band. A preview spectrum
does not recover frequencies missing from, filtered out of or aliased into the
preview stream. Existing legacy firmware/preview capability rules remain.

There is no new device command, channel request, firmware change or saved-data
processing. USB feeds the spectrum from the display consumer, after the existing
nonblocking preview queue. FFT work uses fixed buffers outside recording workers,
with one job in flight, a 2 Hz ceiling and at least three work intervals idle on a
slow PC. Hidden/minimized panels stop collection/computation. The measured
32,768-point transform averages 0.879 ms on this development PC; this is not a
universal performance or hardware recording qualification.

One isolated app250 build reused the checked SDK. Actual-source math/history/UI,
V1/V2 BLE data-feed/transport fixtures, actual250 USB/BLE replay, gain and window
checks passed. Rendered USB and BLE panels were inspected, including supported
minimum layouts. The initial hide-owner defect was fixed before app compilation.
Old gain-test assumptions were updated for the existing V1 LFP-only label and V2
timed sweep; no extra product change or app compilation was needed. Live hardware
and all-profile/endurance tests were not run for this display-only increment.

Receipts/renders: `_artifacts/realtime_spectrum_20261106`; isolated build receipt:
`C:/Frank/Code/USB_PCconsole/_artifacts/realtime_spectrum_20261106/host250/build-qualified.json`.
Published **248-fw1** is unchanged. Development250 also retains the preceding
local249 common-PC-clock changes; neither increment is packaged or published.
