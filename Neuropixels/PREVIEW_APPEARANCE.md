# Preview canvas and WILD-X logo

The NP plot and electrode map share a muted slate canvas. Light channel labels
and captions remain readable, while baselines and inactive contacts are subdued.
Blue, Viridis, Turbo and Grayscale use brighter channel colours; every one of
their 64 rows has at least 4.5:1 contrast against the canvas. These display
palettes retain their hue families and do not encode waveform amplitude.

The same palette entries supply trace pens and map brushes. Physical geometry
ordering, 64-channel pages, AP/LFP gathering, fallback routing, trace geometry,
clipping, reduction, renderer timing, queue, decoder and recorded DAT paths are
unchanged. Waiting and resized canvases use the same background without a white
flash. Appearance resources are initialized once and add no per-frame work.

The executable, main window, preview, installer and uninstaller share
Resources/Waveform.ico. The brain outline carries the neural signal and
wireless arcs. The navigation bar and setup pages use the transparent mark.

The editable artwork is in USB512_interface/USB512_interface/Resources.
Waveform.svg supplies the icon tile, with simpler variants for sizes up to
20 and 40 pixels. Logo.svg and Logo-reverse.svg supply the two background
variants. To regenerate the checked-in resources, run build-icon.ps1 there
with Node.js and sharp available. Only artwork generation needs these tools.
The ICO contains native DIBs at 16/20/24/32/40/48/64/96/128 pixels and
a PNG at 256 pixels.

Run test_np_preview_theme.ps1 for all-palette contrast and rendered pixels,
test_np_preview_mapping.ps1 for existing physical-order/render/input-invariance
checks, and Tests/test_np_system_info.ps1 against the actual Release executable.
These are offline software checks and do not access recording hardware.
