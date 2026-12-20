# Store trailer guide

How to make the Microsoft Store trailer for Mass Image Compressor: a short tutorial video that plays at the top of the listing and shows the app at work, step by step. People and AI agents both follow this guide. `record.ps1` drives the real app with the real mouse while ffmpeg records the screen. `compose.ps1` then turns the recording into the finished trailer, with the same look as the Store screenshots ([README.md](README.md)): numbered steps, captions, smooth zooms and cross-fades.

## Files

| Path | Holds | In git |
|---|---|---|
| `screenshots/trailer/record.ps1` | Makes the screen recording: lays out File Explorer and the app, does the story with the mouse, logs when and where each action happened | Yes |
| `screenshots/trailer/trailer.psd1` | The trailer's segments: which part of the recording, which crop or zoom, which step and caption | Yes |
| `screenshots/trailer/compose.ps1` | Builds the trailer from the recording and `trailer.psd1` | Yes |
| `screenshots/trailer/frame.html`, `end.html`, `hero.html` | The background, step and caption of each segment, the end card, and the Super hero art | Yes |
| `screenshots/trailer/<language>/` (e.g. `zh-Hans/`) | Another language's `trailer.psd1` and end card (see [Other languages](#other-languages)) | Yes |
| `screenshots/trailer/out/` | `trailer.mp4`, `thumbnail.png`, `hero.png` and the rendered frames and segments; other languages in `out/<language>/` | No (generated) |
| `D:\Photos\trailer\recording.mp4` and `recording.mp4.events.json` | The recording and its action log, kept outside the repo because the video is large; other languages in `D:\Photos\trailer\<language>\` | No |

Local paths in this guide, `record.ps1` and `trailer.psd1` are examples from the machine that made 4.3.0. Any folder works: pass another path or change it in `trailer.psd1`.

## Store requirements

Checked on 2026-12-13 against Microsoft's [screenshots, images and trailers](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/screenshots-and-images) page (updated 2026-08-24).

- **Placement:** trailers play at the top of the listing, before the screenshots, but only if the listing also has **Super hero art**: a 16:9 PNG, 1920×1080, with no text. `compose.ps1` makes one from a photo (`out/hero.png`).
- **Video:** MP4 with H.264 video and AAC audio, or MOV. **1920×1080**, at most 2 GB. `compose.ps1` encodes to Microsoft's MP4 settings: High profile, closed GOP of half the frame rate, 2 B-frames, AAC-LC 48 kHz stereo.
- **Length:** no minimum. Microsoft recommends 60 seconds or less. **Ours is about 45 seconds**: long enough to show each step, short enough to watch to the end.
- **Thumbnail:** one PNG per trailer, 1920×1080. We use Store image 1 (`out/thumbnail.png`), so the first thing buyers see is still the "96% smaller" image, now with a play button.
- **Count and title:** up to 15 trailers, each with a title of 255 characters or fewer. One trailer is enough.
- **Centre:** some layouts crop the top and bottom, so key content goes in the middle. Our segment frames keep the step, caption and recording between y = 140 and y = 940.
- **Other:** no age-rating screens. Closed captions (WebVTT) and audio description (MP3) are optional; our trailer has no speech, so it needs neither. Trailers show on Windows 10 version 1607 and later.

The screenshot rules on facts apply here too: only real numbers that the app shows on screen, no price, no competitors (see [Facts to use in the text](README.md#facts-to-use-in-the-text)). One exception, by the project owner's decision (2026-12-13): the end card's tagline calls the app "best-in-class", because that is what the product stands for. Keep it to the end card, and drop it if certification objects.

## The story

A mini tutorial in five numbered steps. Captions say what to do in at most five words; the numbers come from the app's own screen, never from a caption.

| Step | Shows | View | Caption |
|---|---|---|---|
| — | Store image 1 as a title card (also the thumbnail), 3 s | | — |
| 1 | The photo folder dragged from File Explorer and dropped on the app | Explorer and the app | Drop in a whole folder |
| 2 | Sub-Folders ticked, the folder opened to show its three sub-folders | Zooms into the list | Include its sub-folders |
| 3 | Resize → Max Longest Edge, Format → JPEG, each dropdown opened and clicked | Zooms to the settings panel | Pick size and format |
| 4 | Preview opens on the sunflower; the Quality slider is dragged from 80 to 55 | Zooms out to the window | Preview and set the quality |
| 4 | The header's before and after size as the slider settles at 70 | Zooms into the header | See the new size live |
| 5 | Back, Compress All, Processing at 6× speed, then the Done! numbers | The window, then zooms into the results | Compress all in one click |
| — | End card: icon, name, "Optimize, resize and convert images in bulk with best-in-class software", 3 s | | — |

Every click shows a brand red ring, drawn by `record.ps1`. Each segment fades into the next over 0.3 s.

## Before recording

1. **The photo folder:** `D:\Photos\Trip\Holiday 2026`, made by [make-sample-data.ps1](make-sample-data.ps1) along with the screenshots' sample data. It has three sub-folders (`Day 1`–`Day 3`) of eight full-size camera photos each, made from five photos in the test data (`chakdol`, `hathi`, `mahal`, `rasta` and `surajmukhi`), with the sunflower first so Preview opens on it. The list shows every photo as a thumbnail, so the folder holds only photos chosen for the trailer by the project owner (2026-12-13): `colors.jpg` is left out for its third-party brand labels, and the downloaded RAW samples for their licence.
2. **The Store build**, the version being listed: the same `dotnet build ... -p:StoreBuild=true` as in [Driving the app](README.md#driving-the-app).
3. **ffmpeg:** `winget install Gyan.FFmpeg`, or pass `-FFmpeg <path to ffmpeg.exe>` to both scripts. On the machine that made 4.3.0 that is `-FFmpeg C:\ffmpeg-9.0.2_tem\bin\ffmpeg.exe` (a guideline path).
4. **The screen:** at least 1820×800 at 100% display scale, light theme. Turn on Do not disturb, so no notification appears.

## Record

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File screenshots\trailer\record.ps1 -FFmpeg C:\ffmpeg-9.0.2_tem\bin\ffmpeg.exe
```

It takes over the screen for about 80 seconds: **don't touch the mouse or keyboard**. It:

1. Minimizes all windows, as Win+M does, and restores them at the end. Otherwise the window that started the script (a terminal, or VS Code when an agent runs it) or another Explorer window can come to the front and get the clicks.
2. Starts the app with default settings (yours are backed up and restored at the end, as the driver does) and opens File Explorer on `D:\Photos\Trip`, set to Large icons.
3. Places Explorer at the left (0, 0, 660×800) and the app over its right edge (620, 0, 1200×800), with the app in front.
4. Records the area 1820×792 from the screen's top-left corner with ffmpeg's `ddagrab` (Desktop Duplication), at 30 fps with the pointer. Not `gdigrab`: while it records, Explorer ignores the script's clicks.
5. Does the story with the real mouse, moving on eased paths like a hand: drags the folder onto the app, ticks Sub-Folders, opens the folder, picks Max Longest Edge and JPEG, opens Preview, drags the Quality slider to 55 and then 70, goes back, clicks Compress All and waits for Done!.
6. Stops, closes the app and the Explorer window it opened, deletes the `Compressed` output folder and restores your settings.

Besides the video it writes `recording.mp4.events.json`, the time and place of each action: `drag`, `drop`, `subfolders`, `expand`, `resize-open`, `resize`, `format-open`, `format`, `preview`, `slider`, `slider-low`, `slider-set`, `back`, `compress`, `done`. Because `trailer.psd1` gives its times by these names, a new recording usually needs no edits there.

Before every press it checks that Explorer or the app is under the pointer, and before the drop that the app is, and stops otherwise, so a click or drag never lands in another program.

The first click on a Preview link sometimes doesn't open Preview, although the link shows it was pressed. If Preview isn't open 2.5 seconds later, the script clicks once more and logs only the second click.

Look at the recording before composing: Explorer's side pane shows pinned folders, which is why the drag view starts to the right of it.

Recording by hand is also possible (the Snipping Tool's Win+Shift+R, or OBS), but then every time in `trailer.psd1` must be given in seconds, and the click rings need PowerToys' Mouse Highlighter.

## Compose

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File screenshots\trailer\compose.ps1 -FFmpeg C:\ffmpeg-9.0.2_tem\bin\ffmpeg.exe
```

Each segment in `screenshots/trailer/trailer.psd1` is either a card (`Card`, `Seconds`) or a part of the recording:

- `From`, `To`: an action name plus an offset in seconds, such as `'drop+0.5'` or `'resize-open-1'`, or plain seconds. Start a second before a click, so the pointer is seen moving to it.
- `Crop`: `x, y, width, height` in recording pixels; left out, the whole recording. The video box is 1260×800, so crops shaped about 1.576 wide per 1 high fill it. The views for `record.ps1`'s layout are listed at the top of `trailer.psd1`. The script warns when a crop is enlarged more than 2×, which looks soft.
- `CropFrom`: with it, the view zooms smoothly from `CropFrom` to `Crop` over the first `Zoom` seconds (0.8). Both need the same shape. Chain segments so one ends where the next one's zoom starts.
- `Speed`: plays the part faster, such as 6 for Processing and 1.25 for steps with several clicks.
- `Step` and `Caption`: the numbered circle and the text. `<span class="result">...</span>` shows a part in brand maroon.

The script renders each segment's background, step and caption from `frame.html` with headless Edge (as `render.ps1` does for the screenshots), lays the recording's part on it and saves each segment as a lossless file in `out/frames/`. Then it cross-fades the segments, adds a silent audio track and encodes `out/trailer.mp4`. A 45-second trailer takes about two minutes. It renders `out/thumbnail.png` from the first card (Store image 1) and `out/hero.png` from `HeroPhoto`.

To read pixel positions for a new crop, save a frame and open it in Paint, which shows the pointer's position at the bottom:

```powershell
ffmpeg -ss 12 -i D:\Photos\trailer\recording.mp4 -frames:v 1 D:\Photos\trailer\frame-12s.png
```

Watch `out/trailer.mp4` full screen, then in a small window about 640 px wide, the size a buyer sees in the listing.

## Other languages

Each app language gets its own trailer for that language's Store listing: English, Simplified Chinese (`zh-Hans`), Japanese (`ja`), German (`de`) and French (`fr`) since 4.3.0. It is the same story with the app in that language, the language's captions and end card, and that language's Store image 1 as the title card and thumbnail, so make the [screenshots](README.md#other-languages) first.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File screenshots\trailer\record.ps1 -FFmpeg C:\ffmpeg-9.0.2_tem\bin\ffmpeg.exe -Language zh-Hans   # or ja, or de -Region de-DE, or fr -Region fr-FR
powershell -NoProfile -ExecutionPolicy Bypass -File screenshots\trailer\compose.ps1 -FFmpeg C:\ffmpeg-9.0.2_tem\bin\ffmpeg.exe -Config screenshots\trailer\zh-Hans\trailer.psd1
```

- `record.ps1 -Language` starts the app in that language, finds its controls by their translations in `MIC_Source/miCompressor/lang`, and records to `D:\Photos\trailer\<language>\recording.mp4`. File Explorer stays in the Windows language.
- `<language>/trailer.psd1` copies the English segments with translated captions, and its `Language` writes the trailer to `out/<language>/` and gives the captions the language's font. Save it as UTF-8 with BOM: Windows PowerShell reads a file without one as ANSI. The crops are the English ones, as the layout is the same.
- Japanese can wrap between any two characters, and the caption column holds about 7 Japanese characters a line, so `ja/trailer.psd1` breaks each caption with `<br>` where a reader would. Check the captions in the finished trailer for a lone character on a line.
- `record.ps1 -Region de-DE` switches the Windows regional format for the take, so the app's numbers read 9,64 MB as on a German PC, and restores it afterwards (also after a take that was stopped, at the next run). Use it for German and French, as for the screenshots.
- A caption can break at a hyphen, as "Incluez les sous- / dossiers" did in French. Break it with `<br>` where a reader would, as `fr/trailer.psd1` does.
- `<language>/end.html` is the end card with the tagline translated. The app's name stays in English.
- Have someone who reads the language check the captions and the end card before upload.

## Upload

In Partner Center, open the submission's Store listing:

- **Trailers:** add `out/trailer.mp4` with `out/thumbnail.png` and a title such as "Compress a folder of photos in one click".
- **Super hero art:** `out/hero.png`. Without it the trailer doesn't show at the top.

The screenshots stay as they are. The trailer goes before them.

## Review checklist

- [ ] MP4, 1920×1080, under 60 seconds and 2 GB.
- [ ] Starts with Store image 1 and ends with the end card.
- [ ] Every step and caption reads in a 640 px wide player, and each segment is long enough to read its caption.
- [ ] Every click shows its ring, and the pointer is seen moving to it.
- [ ] Zoomed segments are sharp enough to read the numbers.
- [ ] Only the trailer folder's photos appear, including thumbnails in the list.
- [ ] No user names in paths, no Explorer side pane, no notifications, no other windows.
- [ ] The title bar shows the version being listed, wherever it's in view.
- [ ] `hero.png` has no text and no app UI.

## New version

Build the Store version, run `record.ps1` and `compose.ps1` again. The cards update themselves: the title card renders `../store/1-result.html`, so it follows the screenshots. Change the crops in `trailer.psd1` only if the app's layout moved.

The GitHub README can show a smaller copy: GitHub takes videos of 10 MB or less, so make one at 1280 px wide:

```powershell
ffmpeg -i screenshots\trailer\out\trailer.mp4 -vf scale=1280:-2 -crf 28 -an trailer-readme.mp4
```
