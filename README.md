# Adds 2 entirely AI written functions

**Changes tonemapping to SDR Exact when HDR is disabled**

Before when HDR Roll-off was enabled, it would remain enabled in SDR leading to blown out SDR content, this "fork" changes the roll off to SDR-Exact for you

**Adaptive SDR-Exact / HDR Roll-off tonemapping when HDR is enabled**

Measures the brightness against the Windows brightness slider and if a pixel is brighter than whatever the SDR slider is set to, will keep tonemapping @ HDR Roll-off, if not, changes to SDR-Exact POST snip, the view whilst "snipping" has the roll off applied.

Entirely 100% slopped together, but it works

# FixScreenshotHDR

Go to https://github.com/dantistruct/FixScreenshotHDR
