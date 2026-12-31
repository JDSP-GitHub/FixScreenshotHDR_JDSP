using FixScreenshotHDR.Config;

namespace FixScreenshotHDR.Imaging;

/// <summary>
/// Resolves the color mode that is really in effect when automatic SDR-Exact switching is on.
/// The user's saved choice is never overwritten, so it applies again as soon as the override ends.
/// </summary>
public static class AutoColorMode
{
    private const int DxgiColorSpaceHdr10 = 12; // DXGI_COLOR_SPACE_RGB_FULL_G2084_NONE_P2020

    /// <summary>
    /// True only when Windows HDR is on for the output. The CCD "advanced color enabled" bit is not enough,
    /// because Windows 11 also sets it for SDR displays that use automatic color management.
    /// </summary>
    public static bool IsHdrColorSpace(int dxgiColorSpace) => dxgiColorSpace == DxgiColorSpaceHdr10;

    public static ColorMode Resolve(ColorMode selected, bool autoSdrExact, bool hdrActive) =>
        autoSdrExact && !hdrActive ? ColorMode.SdrExact : selected;
}
