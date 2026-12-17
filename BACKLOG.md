# Backlog

Found by the release integrity run on 2026-11-10 (every supported input format to every output format, animations frame by frame, SVG, broken files, RAW, resize, watermark). All of these already existed before the Magick.NET 15 upgrade.

## To be fixed

### 1. Transparent images saved as JPEG get a black background

JPEG has no transparency, and transparent areas come out black instead of white.

- Repro: `dice.png`, `eglite.gif` or `anim-icos.webp` → JPEG. The corner pixel of the output is `#000000`.
- Expected: transparent areas become white.

### 2. Watermark is never applied to GIF input saved as GIF, PNG or Keep Same

GIF → GIF and GIF → PNG go through gifsicle and gif2apng (`ConvertFromGIFToGIF` and `ConvertFromGIFToPNG` in `ImageCompressor.cs`), and that path has no watermark step. It happens at any image size.

- Repro: an 800×450 animated GIF or a 900×600 still GIF, watermark on, output GIF, PNG or Keep Same. No watermark in any frame.
- Expected: watermark in every frame, as with WebP, AVIF and JPEG XL output.

### 3. Watermark is dropped when the watermarked file isn't smaller than the original

When the output has the same format and dimensions as the input and isn't smaller, `MediaFileInfo.IsLargerFileWithoutChange` copies the original over it. It checks for an edit but not for a watermark, so the watermark is lost.

- Repro: `dice.webp` (800×600) → WebP or Keep Same with watermark on. Output is the unwatermarked original, with the "used original file" warning.
- Expected: a watermarked output is always kept.

### 4. Multi-page TIFF saved as JPEG XL keeps only the last page

The pages have no frame delay, so the JPEG XL encoder merges them into one frame, and only the last page is visible. WebP, PNG, AVIF and GIF keep all pages.

- Repro: a 3-page TIFF → JPEG XL. Output has 1 frame showing page 3.
- Expected: show a warning about potential data loss.

### 5. Typo in `WatermarkHelper.WatermarkAllFrames`

The check for different-sized frames reads `f.Height != frames[0].Width`; it should be `f.Width != frames[0].Width`. No visible effect found in testing. `ResizeHelper.ResizeFrames` has the same typo.

### 6. Typo on the pre-compression warning page

"File format will changed as the selected original format is not supported in output." should read "will change". The text is in `WarningHelper.cs`.

### 7. Read a file by its content when its extension's decoder fails

Some "RAW" files are plain JPEGs with a RAW extension. Windows Photos opens them because Windows identifies the format from the content. The app fails:

1. Magick picks its RAW decoder from the extension and rejects the file, so the dimensions read as 0×0.
2. For `.dng`, `.nef`, `.cr2` and `.cr3`, the app tries the Windows decoder first, and it can read these files. But `WindowsImageDecoder` rejects that result because it isn't within 5% of the 0×0 size.

- Repro: `DSC_9101~2 ….NEF` and `IMG_5245.cr2` in `data/unable_to_read_metadata` (both start with the JPEG signature `FF D8`).
- Expected: when decoding by extension fails, detect the format from the content and decode again.

Items 8–11 were found while testing the Native AOT build on 2026-11-10. The JIT build behaves the same, so they existed before AOT.

### 8. Small JPEG XL files have no thumbnail (high priority)

Files under 50 KB skip the thumbnail service: `ImageThumbnailView.UpdateContent` gives them a WinUI `BitmapImage` of the file. WinUI can't decode JPEG XL (its `ImageFailed` fires every time), and this path has no ImageMagick fallback.

- Repro: add `MIC_Source/miCompressor.IntegrationTests/test_imgs/jpeg-xl-test-fixtures` (all 2–15 KB). Every thumbnail is empty.
- Expected: a thumbnail, as for larger JPEG XL files.

### 9. A reused gallery row shows the previous file's thumbnail (high priority)

The compression list reuses rows while scrolling. For files under 50 KB, `ImageThumbnailView.UpdateContent` only sets an image when the row has none (`if (_image.Source == null)`), so a reused row keeps the thumbnail of the file it showed before.

- Repro: a folder with a few hundred mixed images, thumbnails on; scroll fast to the bottom and back. Some rows show another file's thumbnail (seen: colour bars on a JPEG XL row whose image is a gradient with a yellow circle).
- Expected: every row shows its own file's thumbnail, or none while it loads.

### 10. Saved output settings are reset after every app update (medium priority)

Each settings file stores `typeof(T).AssemblyQualifiedName`, which includes the app version (`Mass Image Compressor, Version=4.2.2.0`). After an update the type no longer matches, the fallback can't read the value, and the defaults are used. This is deliberate: a settings file from an older version can't crash the new one.

- Repro: save settings, change the app version, start it. Output settings are back to defaults.
- Fix: first make reading a settings file crash-proof (an old, partial or broken file falls back to defaults for what it can't read, never throws), then stop comparing the version, so settings survive updates.

### 11. Preview of an unreadable image shows no error (low priority)

For a corrupt or unsupported file, the preview is blank and the dimensions read "0 x 0". The prompt "Click "Compressed" (Ctrl + T) To Estimate/Toggle" stays even when Compressed is already selected.

- Repro: a 200-byte file named `corrupt.jpg`, open its preview, then toggle Original/Compressed or change the format.
- Expected: a message that the image can't be read, as on the error page after compressing.

Items 12–14 were found while replacing ffmpeg for animated PNG on 2026-11-18. All existed before that change.

### 12. Animated WebP: areas that turn transparent become black in every animated output

libwebp stores an opaque first frame without an alpha channel, and a frame that clears an area as a small patch marked "replace, don't blend". `ResizeHelper.ResizeFrames` coalesces frames of different sizes on a canvas copied from the first frame, which has no alpha channel, so the cleared area comes out black. Seen with PNG output. It happens before any writer runs, so WebP, GIF and AVIF output go through the same step (not yet checked). `ApngWriter` already adds the alpha channel before its own coalesce.

- Repro: `ApngTests.Writer_KeepsTransparency_WhenTheFirstFrameHasNoAlphaChannel` builds such a WebP. Compress it to PNG or WebP; frame 2's bottom-right area is black instead of transparent.
- Fix: give the first frame an alpha channel (`Alpha(AlphaAction.Set)`) before `Coalesce` when any frame has one.

### 13. Animated WebP to JPEG XL: replaced areas show the previous frame

Magick's WebP reader drops libwebp's "replace, don't blend" flag, so such a patch reads as drawn over the previous frame. JPEG XL output keeps partial frames as they are (`keepPartialFrames`), so a cleared area shows the previous frame instead of transparency.

- Repro: the same WebP as item 12, compressed to JPEG XL. Frame 2's bottom-right area is red instead of transparent.
- Expected: transparent, as in browsers.

### 14. Coalescing twice blends semi-transparent pixels twice (found by reading the code, not yet reproduced)

Magick's `Coalesce` leaves the first frame marked "draw the next frame over me", so coalescing already-coalesced frames blends semi-transparent pixels again (alpha 108 becomes 170). `ResizeHelper.ResizeFrames` and `WatermarkHelper.WatermarkAllFrames` each coalesce, and because of the item 5 typo every non-square animation counts as having different-sized frames. A non-square animation with semi-transparent areas and watermark on is likely coalesced twice, in any output format. `ApngWriter` avoids it by coalescing only partial frames, and the JPEG XL path by `SetFramesToReplacePrevious`.

- Fix: after each coalesce, mark the frames as replacing the previous one (as `SetFramesToReplacePrevious` does).

Items 15–18 were found while testing every screen under other Windows regions and with non-English file names on 2026-12-17. All existed before that work.

### 15. "Show Thumb" shows no thumbnails in folders that are already open

- Repro: add a folder, open it in the compression list, then choose Show Thumb. Rows stay without thumbnails. Choosing Show Thumb before opening the folder works.
- Expected: open rows get their thumbnails at once, and lose them with No Thumbs.

### 16. "Fixed in Frame (Print)" saves 72 DPI, and "Fixed Width" saves 300 DPI

`MetadataCopyHelper.Copy` uses 300 DPI for `FitInFrame` and `FixedWidth`. The second was probably meant to be `FixedInFrame`, the other print option.

- Repro: JPEG output with metadata copied, resize Fixed in Frame (Print). The file says 72 DPI, so it prints at the wrong size.
- Expected: 300 DPI for both print options, 72 for the rest.

### 17. A read-only GIF saved as GIF leaves an `_exiftool_tmp` file beside the output

`ConvertFromGIFToGIF` copies the original with its read-only attribute. The tools then can't change the copy, so it isn't optimized, and ExifTool leaves its temporary file behind.

- Repro: mark an animated GIF read-only and compress it to GIF without resize.
- Fix: clear the read-only attribute on the copy.

### 18. Replace Original writes a JPEG into a file still named `.TIF`

TIFF isn't an output format, so Keep Same converts it to JPEG, and Replace Original keeps the old name. The pre-compression page does warn that the format changes.

- Repro: compress `IMAGE.TIF` with Replace Original and a resize. The result is JPEG data in `IMAGE.TIF`.
- Expected: not decided. Either skip such files or give them the new extension.

## Deferred unless it causes a problem or users ask for it

- **JPEG XL from GIF or low-colour images can be much larger than the source.** The app tries lossless for low-colour images and keeps the smaller of lossy and lossless, which can still be bigger than the GIF. `eglite.gif` 15.5 KB → 98 KB. The app shows the "file size increased" warning.
- **A truncated animated GIF saved as GIF reports success.** The output is as truncated as the input, and Windows still shows the frames that survived.
- **A watermark wider than the image is cropped on the left** instead of being scaled down to fit.
- **Multi-page TIFF pages get a 10–100 ms frame delay** in WebP, PNG and AVIF output. The source pages have none.
- **After Cancel, the result screen says "Done!"**, with the cancelled count below it. Images that were mid-compression when Cancel was pressed still finish and are saved (complete and valid), but they're counted as cancelled. For example, 11 files were written while the screen said 7 processed and 43 cancelled.
- **Icon output of an animated image shows a generic error.** The error page says "Compression failed due to unsupported format features or file corruption" instead of "Icon doesn't support animated images".
- **These supported input extensions have never been tested**, for lack of samples: 3fr, crw, dcr, erf, gpr, iiq, kdc, mef, mos, mpo, mrw, nrw, pef, raw, rwl, sr2, srf, srw, x3f.
