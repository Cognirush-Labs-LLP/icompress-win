# Store screenshots guide

How to make the Microsoft Store screenshots for Mass Image Compressor: what each image shows, how to capture the app, how to build the final images and how to check them. People and AI agents both follow this guide. Do the steps in order and every image can be rebuilt for the next version.

## Folders

| Folder | Holds | In git |
|---|---|---|
| `screenshots/guide/` | This guide, shared art (`assets/`) and `make-sample-data.ps1` | Yes |
| `screenshots/<version>/` (e.g. `4.3.0/`) | Real captures of the app window, or part of it, and nothing else: no text, arrows or backgrounds. The GitHub README can use them too | Yes |
| `screenshots/store/` | One HTML page per Store image and `render.ps1`, which turns the pages into PNGs | Yes |
| `screenshots/store/out/` | The rendered Store PNGs | No (generated) |
| `screenshots/trailer/` | The Store trailer: `record.ps1` (screen recording), `trailer.psd1` (segments), `compose.ps1` and its HTML cards; see [trailer.md](trailer.md) | Yes (`out/` is generated) |

The HTML pages place the captures on a background and add headlines, arrows and badges, so changing an image means editing HTML rather than using an image editor.

## Store requirements

Checked on 2026-12-13 against Microsoft's [screenshots and images](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/screenshots-and-images) page.

- **Size:** 1366×768 at minimum; 4K (3840×2160) is supported. **We use 1920×1080**, the size Store listings already show. `render.ps1 -Scale 2` gives 3840×2160 if it's ever needed, but then the captures must be taken at 200% display scale (see [Capture rules](#capture-rules)).
- **Format:** PNG, at most 50 MB each, landscape.
- **Count:** up to 10 desktop screenshots. Microsoft suggests at least 4. We use 5.
- **Order:** the listing shows them in upload order. Most visitors look at the first two or three, so image 1 must make the case by itself.
- **Caption:** optional, 200 characters or fewer, one per screenshot. The captions below are ready to paste.
- **Bottom third:** "Keep critical visuals and text in the top two-thirds of the image. Text overlays may appear on the bottom third." Put headlines, numbers and badges in the top 720 px. Only less important parts of the app window go below that.
- **Marketing text:** Microsoft says "Don't add additional logos, icons, or marketing messages to your screenshots." Our earlier listings had headline text and award badges and were accepted. We still use overlay text, but keep it to plain facts about the app (what it does, real numbers, real awards, our history), and the app UI stays the largest element. No superlatives such as "best" or "#1", no prices, and no competitors.
- **Contrast:** avoid extremely light or dark backgrounds and harsh stripes.

The trailer and its Super hero art have their own guide: [trailer.md](trailer.md). Other listing images are optional and not covered here. The app tile icon is 300×300.

## Facts to use in the text

Use only these, and check them again for each version. A claim that isn't true is a Store policy problem.

- **History:** first released in **November 2008**. Write both: "18+ years, since 2008". The number tells a buyer more at a glance, and "since 2008" makes it checkable. Years = the current year minus 2008, less 1 before November. Update it for each listing; in 2026 it is **18+**.
- **Awards:** SourceForge "Open Source Excellence" and "Users Love Us". Show a badge only if its file is in `guide/assets/badges/` (see [Art assets](#art-assets)).
- **Privacy:** images are processed on the PC and never uploaded. The app has no ads and no telemetry, and the landing screen says "Pure software! No bloat, no telemetry, no limits." The only network call is the update check.
- **Purchase:** one-time purchase, no subscription. Don't show the price in an image: prices vary by region and change during sales.
- **Input:** JPG, PNG, WebP, GIF, TIFF, AVIF, HEIC (iPhone), JPEG XL, SVG, PSD and camera RAW (CR2, CR3, NEF, ARW, DNG and more). The full list is on the landing screen.
- **Output:** JPEG, PNG, WebP, AVIF, JPEG XL, GIF and ICO, or the same format as the input.
- **Features:** batch compression of folders with sub-folders, name and size filters, side-by-side preview, resize (by percentage, longest edge, width or height, print frame), metadata control, rename with suffix or prefix, watermark, crop and rotate.
- **Results:** use the numbers the app shows in the capture, never invented ones. "Up to 90% smaller" is only allowed if a capture in the set shows 90% or more.

## What buyers care about

Most people searching the Store want one of these. Write headlines in these words rather than in the app's terms.

1. **Smaller photos** for email, WhatsApp, upload limits, websites, or to free up disk space. Say "2 MB → 200 KB" or "90% smaller", not "quality 80".
2. **Many photos at once.** Say "a whole folder in one click".
3. **Converting formats.** "HEIC to JPG" is the most common. WebP and AVIF matter for websites.
4. **Resizing** to a set size.
5. **Trust:** no ads, no upload, nothing hidden, and a long history.

Free tools cover part of this. Our case for the purchase is all of the above in one app, offline, with no ads and nothing to sign up for, from the same developer since 2008. Make that case with facts and never mention a competitor.

## The image set

Overlay text in all five images must be readable at a quarter of full size (see [Review checklist](#review-checklist)).

### 1. Main image: the result

- **Purpose:** this is what people see first. It answers "what does it do and why pay for it" in three seconds.
- **Capture:** `preview-jpg.png`, the Preview screen with the sunflower photo (`surajmukhi.jpg`, 4000×3000). Quality 80, Max Longest Edge 1920, Format JPEG. The header must show the before and after size and a reduction of 85% or more. 4.3.0 shows 9.64 MB → 371.79 KB, 96.23%.
- **Overlay:** the headline states the result with the real numbers from the header: "Photos **96% smaller.** Same quality." with the number in brand maroon, plus "9.6 MB → 372 KB". The 96% comes from compressing and resizing for upload; compressing at the same resolution typically gives about 90%. Add short feature tags people search for (Batch folders, Resize, HEIC → JPG, WebP, AVIF, JPEG XL). Add four checks: "18+ years, since 2008", "Photos never leave your PC", "No ads, no subscription", "No file limits". Put the award badge large in the empty bottom-left: it supports the checks, so it may sit in the bottom third.
- **Caption:** "Make photos up to 96% smaller for email, upload and sharing, with no visible loss. Compress, resize and convert in bulk. Offline, no ads, since 2008."

### 2. Every option on one screen

- **Purpose:** shows the range of features without a long list.
- **Capture:** `landing.png` (empty list, Save at showing the default 'Compressed' Folder In Selected Folder), plus `landing-dropdown-saveat.png`, `landing-dropdown-resize.png` and `landing-dropdown-format.png`, full-window captures with one dropdown open (the format list must include JPEG XL). Also `landing-print-frame.png`, with the print-size controls shown when Fit in Frame (Print) is selected. The page crops each dropdown out of its capture.
- **Overlay:** headline "Every option on one screen". The window at 80%, with each dropdown cropped out and enlarged 1.35× so its items read even when the Store shows the image small. Each callout has a label and an arrow from the control it opens: Resize and Convert to on the right, Print sizes under Resize (it appears when a print frame is picked), and Save at just below its control, where the real menu opens.
- **Caption:** "All settings on one screen: resize by size, percentage or print frame, convert to JPEG, PNG, WebP, AVIF or JPEG XL, keep or strip metadata, and choose where to save."

### 3. A whole folder in one click

- **Purpose:** batch work is the main reason to use this app rather than a web tool.
- **Capture A:** `batch-folder.png`, the landing screen with the sample `data` folder added (see [Sample data](#sample-data)) and Sub-Folders ticked, expanded so all five sub-folders show with their counts and sizes. The File Size filter is on (Bigger Than 1 MB), which gives "97 of 111". A File Name filter such as `*.jpg` would hide the RAW and Website folders, because folders with no match disappear. Max Longest Edge 1920, Format JPEG, Save at `D:\Photos\Compressed`.
- **Capture B:** `processing.png`, the Processing screen about halfway through, with 0 failed and 0 warnings and a large Reduced %. 4.3.0 shows 47 of 97 processed, 513.22 MB → 22.86 MB, 95.55%. The window is mostly empty, so the page crops it to the chart and numbers.
- **Overlay:** headline "A whole folder in one click". An arrow from Compress All in capture A to capture B.
- **Caption:** "Add whole folders with sub-folders, filter by name or size, and compress hundreds of photos at once. Your photos never leave your PC."

### 4. Convert between formats

- **Purpose:** catches people searching "HEIC to JPG", "WebP" or "AVIF".
- **Capture:** `convert-heic-to-jpg.png`, `convert-png-to-webp.png` and `convert-jpg-to-avif.png`: the Preview header strip only (file name, then source size → output format and size, and % reduced), cropped from a Preview capture with Max Longest Edge 1920. Only the strip is kept, because the HEIC and PNG samples aren't photos we may show. 4.3.0 shows 86.31%, 87.06% and 97.54%. Also `preview-avif.png`, the full Preview window of the sunflower converted to AVIF, so the image has a photo and the app's Format setting.
- **Overlay:** headline "Convert iPhone HEIC to JPG, and more". The three conversions as large text ("HEIC → JPG  86% smaller"), each above its header strip as proof, with the AVIF Preview window beside them and its Format setting ringed. Below: the landing screen's list of supported input formats, cropped from `landing.png`.
- **Caption:** "Convert iPhone HEIC, camera RAW, PNG and more to JPEG, PNG, WebP, AVIF or JPEG XL, one photo or thousands at a time."

### 5. Watermark, crop and rotate

- **Purpose:** extras that simple free tools lack. Buyers who scroll this far are close to buying.
- **Capture:** `watermark-settings.png` (the Watermark Settings dialog over the Preview, with `D:\Photos\watermark.png` at 70% opacity), `preview-watermark.png` (the sunflower with the watermark applied) and `edit-crop.png` (the Edit screen with a 4:5 crop box). The watermark is an image ("© Your Name", made by `make-sample-data.ps1`), because the app's watermark is a PNG you supply.
- **Overlay:** headline "Watermark, crop and rotate". The Preview with the watermark ringed and the Edit screen overlap diagonally, both at 80%. Each has a dark tag saying how it applies, because a buyer would otherwise assume both work in bulk: "Watermark: every photo in the batch" and "Crop & rotate: one photo at a time". `watermark-settings.png` isn't used: a third window would cover the watermark. Swap it in for the Edit screen if the settings matter more than the crop.
- **Caption:** "Protect your photos with your own watermark image, and crop or rotate them before compressing."

A 6th image would mostly repeat these. Add one only for a major new feature.

## Capture rules

- **Window captures only.** The `screenshots/<version>/` folder holds what the app shows, uncropped or cropped to a part of the window, with no edits.
- **Light theme, 100% display scale.** Captures are placed at their true pixel size so they stay sharp in a 1920×1080 image. Shrinking slightly (to no less than 80%) is fine. Only small callouts such as open dropdowns may be enlarged, up to 1.4×, because they must still read when the Store shows the image small. For `-Scale 2` output, capture at 200% scale instead.
- **Window size:** about 1200×800 for full-window captures (`resize:1200,800`). The window has to fit on screen: this machine's screen is 1820×1018.
- **No personal details.** No user names in paths (use something like `D:\Photos\Compressed`), no faces of real people, no private file names.
- **Rights:** only photos you took yourself or ones whose license allows commercial use.
- **Clean state:** no warnings or errors on screen and no "Update Now!" link; use the release build of the version being listed. The title bar shows the version, which must match the listing.
- **Names:** `<screen>-<detail>.png`, lowercase, for example `preview-jpg.png`, `landing-dropdown-resize.png`, `batch-folder.png`, `processing.png`. Each capture gets its own name; no numbers, because the README may use them too.
- **Store build:** capture the Store build (`-p:StoreBuild=true`). It has no update check and no SourceForge or donation links, so it matches what Store customers see.
- **Default settings:** start every capture from default settings (`-CleanConfig`) and set only what the brief asks for.
- **No focus outlines:** the app draws a black outline around the control that last had keyboard focus. Before each capture, put focus in an empty text box instead (`"type:- none -:"` focuses Suffix; on the landing screen `type:InputPathTextBox:`).

### Sample data

Keep the sample photos **outside the repo**, because compressing writes a `Compressed` folder next to the input. [make-sample-data.ps1](make-sample-data.ps1) builds `D:\Photos\data` from the test photos in `D:\work\cognirush\data`. It makes 111 files (1.18 GB as the app counts it) in the sub-folders `Vacation`, `Nature`, `Phone Camera`, `RAW` and `Website`, mixing JPG, HEIC, RAW, PNG and WebP, and gives them camera-style names such as `IMG_2001.jpg`. The files are hard links that repeat a few photos, so the folder uses almost no disk space. Rerunning the script rebuilds it.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File screenshots\guide\make-sample-data.ps1
```

The short path `D:\Photos\data` is chosen because it shows in image 3. The large camera photos (10–26 MB) keep the Processing screen up long enough to capture. The script also builds `D:\Photos\Trip\Holiday 2026`, the trailer's photo folder (see [trailer.md](trailer.md#before-recording)).

**Which photos may be seen.** Only `surajmukhi.jpg` (the sunflower, `IMG_4001.jpg` and others in the sample folder) is confirmed as ours for commercial use. It is the only photo shown large: the Preview in images 1 and 5, and the Edit screen. The other sample photos may appear only as file names and sizes in lists. Several are downloaded camera samples whose licence doesn't cover marketing.

### Driving the app

Agents: use the `run-mass-image-compressor` skill (`.claude/skills/run-mass-image-compressor/`, whose SKILL.md lists every step). Its driver starts the release build, runs the steps you give it and restores your saved settings afterwards. `shot:` captures the window and misses open dropdowns and dialogs; `screen:` captures the window's area of the screen, so it includes them but takes over the screen briefly. Captures land in `%TEMP%\mic-driver\shots\`.

These runs made 4.3.0, from the repo root in Windows PowerShell. Build the Store version first:

```powershell
dotnet build MIC_Source\miCompressor\miCompressor.csproj -c Release -p:Platform=x64 -p:GenerateAppxPackageOnBuild=false -p:StoreBuild=true
$d = '.claude\skills\run-mass-image-compressor\driver.ps1'
$sunflower = 'D:\Photos\data\Nature\DSC_3001.jpg'

# Image 2: landing screen, dropdowns, print frame
powershell -NoProfile -ExecutionPolicy Bypass -File $d -CleanConfig "move:0,0" "resize:1200,800" "click:Remove All" "location:'Compressed' Folder In Selected Folder" "type:InputPathTextBox:" sleep:1 shot:landing "open:OutputLocationSettingsDropDownButton" screen:landing-dropdown-saveat key:Esc "open:DimensionStrategyComboBox" screen:landing-dropdown-resize key:Esc "open:OutputFormatCombobox" screen:landing-dropdown-format key:Esc "pick:DimensionStrategyComboBox:Fit in Frame (Print)" "type:InputPathTextBox:" sleep:1 shot:landing-print-frame

# Image 1 and 5: Preview, watermark, Edit
powershell -NoProfile -ExecutionPolicy Bypass -File $d -CleanConfig -ImagePath $sunflower "move:0,0" "resize:1200,800" "pick:DimensionStrategyComboBox:Max Longest Edge" "format:JPEG" expand preview sleep:3 "type:- none -:" sleep:2 shot:preview-jpg "click:Apply Watermark" sleep:2 "type:WatermarkPathBox:D:\Photos\watermark.png" "slider:OpacitySlider:70" "type:InputBox:" "type:WatermarkPathBox:" sleep:3 screen:watermark-settings "click:Close" sleep:4 "type:- none -:" sleep:2 shot:preview-watermark "click:PreviewEditButton" sleep:3 "click:4:5" sleep:2 shot:edit-crop

# Image 4: one Preview per conversion; then crop each to its header strip (x 0-560, y 82-144)
foreach ($c in @(@('D:\Photos\data\Phone Camera\IMG_4003.heic','JPEG','convert-heic-to-jpg'), @('D:\Photos\data\Website\banner-001.png','WebP','convert-png-to-webp'), @($sunflower,'AVIF','convert-jpg-to-avif'))) {
  powershell -NoProfile -ExecutionPolicy Bypass -File $d -CleanConfig -ImagePath $c[0] "move:0,0" "resize:1200,800" "pick:DimensionStrategyComboBox:Max Longest Edge" "format:$($c[1])" expand preview sleep:5 "type:- none -:" sleep:2 "shot:$($c[2])"
}

# Image 3: the folder, then Processing about halfway (about one photo a second, so 46 s for 97)
powershell -NoProfile -ExecutionPolicy Bypass -File $d -CleanConfig -ImagePath D:\Photos\data "move:0,0" "resize:1200,800" "click:Sub-Folders" "location:Specify Output Folder" "folder:D:\Photos\Compressed" "click:File Size" "pick:DimensionStrategyComboBox:Max Longest Edge" "format:JPEG" expand sleep:1 shot:batch-folder compress sleep:46 shot:processing
Remove-Item D:\Photos\Compressed -Recurse -Force
```

Look at every capture before keeping it: the title bar shows the version, nothing has a focus outline, and no personal path is visible.

People: take the same screens by hand with Win+Shift+S (window mode), or Alt+PrtScn for the active window.

### Compress the captures with the app

Every PNG in `screenshots/<version>/` is compressed by Mass Image Compressor itself, using the defaults: Format Keep Same, Allow Quality Loss in PNG ticked, Quality 80. Copy the kept captures to a temporary folder and compress that folder into another temporary folder:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File $d -CleanConfig -ImagePath <kept captures> "location:Specify Output Folder" "folder:<temporary output>" compress sleep:25
```

Compare a crop of the original and the result at 100% zoom: text must stay crisp, with no visible colour banding. Then copy the results into `screenshots/<version>/`. For 4.3.0 the 14 captures went from 7.6 MB to 2.8 MB with no visible difference.

## Building the Store images

Each image is one page: `1-result.html`, `2-options.html`, `3-batch.html`, `4-convert.html` and `5-extras.html` in `screenshots/store/`. Every page starts with `<base href="../4.3.0/">`, so its captures are named without a folder and one line per page picks the version. The page links `../guide/assets/shared.css`, which provides these classes:

- `.headline`, `.sub`, `.result` (maroon), `.accent` (blue) and `.pill`/`.pills` for text;
- `.shot` for a whole capture, with `width` set to show it at 80–100%;
- `.crop` for part of a capture: `<div class="crop" style="--x:..; --y:..; --w:..; --h:..; left:..; top:.."><img src=".."></div>` shows the `--w`×`--h` area starting at (`--x`, `--y`) in the capture;
- `.ring` for a brand red outline that points at a control or number;
- `svg.lines` for arrows.

Open a page in Edge to see it at full size while editing.

- **Canvas:** the page is exactly 1920×1080 CSS pixels with no scrollbars. Absolute positioning is fine: the canvas never changes size.
- **Background:** the soft warm-to-teal gradient from the 4.2 images, defined in `shared.css`. It's not too light, so Store overlays stay readable.
- **Type:** Segoe UI Variable Display, built into Windows 11. Headline 80–110 px bold, supporting text at least 36 px, nothing below 28 px. One headline per image, under about 8 words.
- **Captures:** shown at 100% (80% at the smallest) with a soft shadow (`.shot`, or `.crop` for a part). Captures of dropdowns or other parts of the window get the same shadow and a 1 px border.
- **Colours:** the brand colours from the app icon. Maroon (`--maroon`) for results such as "96% smaller" and for check marks; brand red (`--mark`) for rings and arrows. The app's blue (`.accent`, `--blue`) is only for the arrow in "9.6 MB → 372 KB" and "one click", where it echoes the app's UI.
- **Arrows:** 7 px brand red with a filled head (the `marker` in `shared.css`'s comment). Every arrow starts at the control it explains and ends at the callout or result it leads to.
- **Layout:** headline top-left or top-centre, with the app window the largest element. Everything important stays above y = 720.
- **Consistent set:** same background, type and colours on all five, so they read as one set when side by side.

Render all pages (uses Microsoft Edge in headless mode, which is built into Windows):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File screenshots\store\render.ps1            # 1920x1080
powershell -NoProfile -ExecutionPolicy Bypass -File screenshots\store\render.ps1 -Scale 2   # 3840x2160
```

The PNGs go to `screenshots/store/out/`, which git ignores. Upload them in Partner Center in number order and paste the captions from [The image set](#the-image-set).

### Art assets

`guide/assets/` holds what the pages share:

- `shared.css`: background, fonts, colours, window shadow, arrow and badge styles.
- `badges/`: the SourceForge award badges, as downloaded from the project's SourceForge page. `oss-open-source-excellence-white.svg` is here. "Users Love Us" is not yet: until it is added, image 1 shows only the one badge.
- The app icon is not copied: pages use `../../Art/Icon/mic_256.png` directly.

## Review checklist

Check each rendered PNG before uploading:

- [ ] Exactly 1920×1080 (or 3840×2160), PNG, under 50 MB.
- [ ] Shrunk to a quarter (480 px wide), the headline is still readable and image 1 still gets its point across.
- [ ] Headlines, numbers and badges are above y = 720.
- [ ] Every number in the text matches the capture it sits next to.
- [ ] The title bar shows the version being listed.
- [ ] No personal paths, names or faces; no warnings or errors on screen.
- [ ] No price, no competitor, no "best" or "#1".
- [ ] All five look like one set.
- [ ] Captions are 200 characters or fewer.

## New version

1. Check [Store requirements](#store-requirements) against Microsoft's page and update the "Checked on" date.
2. Update [Facts to use in the text](#facts-to-use-in-the-text): years, formats, new features.
3. Create `screenshots/<new version>/` and recapture every screen the UI change touched. Reuse the sample data.
4. Change `<base href>` in each page to the new folder, update numbers in the overlay text to match the new captures, check the ring and crop positions (they're in capture pixels, so they move if the UI moved), render and run the checklist.
5. Optionally, point the GitHub README's screenshots at the new folder.
