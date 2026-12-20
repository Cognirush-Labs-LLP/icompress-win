---
name: run-mass-image-compressor
description: Build, run, and drive Mass Image Compressor (the WinUI 3 app in MIC_Source/miCompressor). Use when asked to start or launch the app, click through its UI, take a screenshot, check a UI change in the real app, compress an image through the UI, or run its integration tests.
---

Mass Image Compressor is a Windows-only WinUI 3 desktop app. Drive it with `.claude/skills/run-mass-image-compressor/driver.ps1`, which launches the real app, runs the steps you give it through UI Automation, kills it, and restores the user's saved settings.

All commands run from the repo root in PowerShell.

## Prerequisites

Windows, Windows PowerShell 5.1 (`powershell.exe`, not `pwsh`: the driver needs .NET Framework's UI Automation) and the .NET 10 SDK, since the app targets .NET 10. There's no `global.json`. This was verified with SDK 10.0.403:

```powershell
dotnet --version
```

## Build

```powershell
dotnet build MIC_Source\miCompressor\miCompressor.csproj -c Release -p:Platform=x64 -p:GenerateAppxPackageOnBuild=false
```

About 40 seconds. The driver runs `MIC_Source\miCompressor\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\Mass Image Compressor.exe`, which runs unpackaged even though the project is set up for MSIX. Rebuild first: the driver doesn't, and it will happily test a stale exe.

## Run (agent path)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude\skills\run-mass-image-compressor\driver.ps1 formats state shot:start
```

Each argument is a step. Steps run in order, and a failed step stops the run with exit code 1. Screenshots land in `%TEMP%\mic-driver\shots\`. **Look at them.**

| Step | What it does |
|---|---|
| `state` | Prints the format and whether Preview, Quality, Resize, Metadata, Watermark and Rename are showing |
| `tree` | Prints every visible control with its automation id: start here to find a control |
| `formats` | Prints the format dropdown's items in order |
| `format:<label>` | Selects a format, such as `format:Icon` or `format:JPEG XL` |
| `location:<label>` | Selects where to save, such as `location:Specify Output Folder` |
| `folder` / `folder:<path>` | Prints or sets the output folder |
| `expand` | Expands the compression list down to file rows |
| `preview` | Clicks the first Preview link, and once more if Preview doesn't open: the first click sometimes doesn't |
| `edit` | Clicks the first Edit link, which opens the Edit screen |
| `click:<id or name>` | Clicks a control through UI Automation, by automation id or visible name, such as `click:EditDone` or `"click:Remove All"`. A link's name can end in `*`, such as `"click:Warnings (*"`. Doesn't use the mouse |
| `add:<path>` | Adds a file or folder to the compression list through the input box |
| `config:<key>` | Prints a saved setting's file, such as `config:Edit.LastCropRatio`. Settings are restored when the driver ends |
| `key:<name>` | Presses `Left`, `Right`, `Up`, `Down`, `Enter` or `Esc`. Fails without sending anything unless the app is in front |
| `resize:<width>,<height>` | Resizes the window |
| `shown:<id>` | Prints whether a control with that automation id is on screen |
| `rect:<id>` | Prints a control's position and size on screen |
| `text:<id>` | Prints a text control's content by automation id |
| `type:<id or name>:<text>` | Types into a text box and leaves it focused, such as `type:EditWidthBox:800`. With no text, only focuses it: a two-way bound box such as `WatermarkPathBox` saves its text when focus moves away, and an empty box with focus hides another control's focus outline before a screenshot (`"type:- none -:"` focuses Suffix) |
| `pick:<id>:<label>` | Selects an item in a combobox or a drop-down button's menu, such as `"pick:DimensionStrategyComboBox:Max Longest Edge"` or `pick:FileNameFilterModeDropdown:Glob` |
| `open:<id>` | Opens a dropdown and leaves it open for `screen:`. `key:Esc` closes it |
| `move:<x>,<y>` | Moves the window. At `move:0,0` the Save at menu has room to open downward instead of past the window's top |
| `value:<id>` | Prints a text box's content, such as `value:EditWidthBox` |
| `slider:<id>:<value>` | Sets a slider, such as `slider:EditZoomSlider:769`. The Edit screen's zoom slider takes a position from 0 to 1000 spaced by ratio (769 is 100%), and the zoom shows in `text:EditZoomText` |
| `number:<id>:<text>` | Types into a number box, leaves it so the value is applied, and prints what it then shows. Without `:<text>` it only prints. Ids: `PercentageBox`, `PrimaryEdgeBox`, `numboxShortEdge`, `numboxLongEdge`, `PrintMarginBox`, `FileSizeFilterBox`, `MinDimensionBox`, `MaxHeightPercentageBox` |
| `checked:<name>` | Prints whether a checkbox is ticked and enabled |
| `texts` | Prints every visible text on one line |
| `counts` | Prints the compression list's counts and sizes, such as `2 of 5`, which show what a filter selected |
| `size:<path>` | Prints an output image's width and height (formats Windows' GDI+ can read, such as PNG and JPEG) |
| `menu` / `menu:<shot>` | Right-clicks the file's row, prints the menu, and optionally takes a screenshot of it |
| `hover:<text>` | Moves the real mouse over a visible text, such as `hover:photo.jpg` with Thumb On Mouse. Use `screen:` afterwards, as `shot:` misses the popup |
| `wheel:<text or x,y>:<notches>` | Turns the real mouse wheel over a visible text, or a point in the window as measured on a `shot:` (rows move as they scroll, so a point is steadier). Negative notches scroll down, such as `wheel:400,600:-20`. Moving your own mouse during it sends the turns elsewhere |
| `scroll:<file name>` | Scrolls the compression list to a file's row. Rows far outside the view don't exist yet, so go in steps |
| `language:<menu item>` | Picks a language on the start screen, such as `language:简体中文` or `language:Use Windows language`, and follows the app through its restart. The list must be empty (`"click:Remove All"` first) |
| `compress` | Clicks Compress All |
| `finish` | Waits for the batch to end, accepting the warnings page if it appears |
| `waitfile:<path>` | Waits up to 60 seconds for an output file |
| `shot:<name>` | Screenshots the window's visible frame without bringing it forward. Misses popups |
| `screen:<name>` | Screenshots the screen area of the window's visible frame, popups included. Brings it forward |
| `fit` | Prints every text the app found cut off since the last `fit` (a text set to end with "..." when too long, such as in the closed print size dropdown, is left out), as `CUT OFF: key \| text \| problem \| control`, or `all texts fit`. Waits 1.5 seconds first: the app checks every half second and reports a text only when two checks in a row find it |
| `sleep:<seconds>` | Waits |

Compress the bundled sample to Icon and check the result screen:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude\skills\run-mass-image-compressor\driver.ps1 "format:Icon" compress "waitfile:$env:TEMP\mic-driver\input\Compressed\sample.ico" shot:done tree
```

Options, placed before the steps:

- `-ImagePath <file or folder>`: input to use. By default a sample is copied to `%TEMP%\mic-driver\input\`.
- `-SavedFormat <number>`: start as if that format were saved, using the `OutputFormat` enum's value. For example, 7 is Icon:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude\skills\run-mass-image-compressor\driver.ps1 -SavedFormat 7 state
```

- `-CleanConfig`: start with default settings instead of the saved ones. They're restored afterwards as usual.
- `-Region <code>`: run with another Windows regional format (decimal separator, dates, casing), such as `de-DE`, `ru-RU` or `tr-TR`. The display language stays the same. It changes the user's own Windows setting while the app runs, saves it first to `<OutDir>\region.backup.reg` and restores it afterwards. If a run is killed, the next run restores it. It waits 3 seconds after the switch, as an app started at once sometimes still got the old format; check the numbers on screen all the same.
- `-Language <code>`: start in that language, such as `en` or `zh-Hans`, or `windows` for the Windows language. Keep writing steps in English, such as `"format:Keep Same"`: the driver looks up the translation in `lang`. Text that the driver prints is as shown in the app.
- `-Exe <path>`: run a different build.
- `-OutDir <folder>`: use a different folder than `%TEMP%\mic-driver`.

## Test

The integration suite calls the compressor directly, without any UI. For changes under `core/`, this is usually the faster check. See `MIC_Source\miCompressor.IntegrationTests\IcoOutputTests.cs` for the pattern.

```powershell
dotnet test MIC_Source\miCompressor.IntegrationTests\miCompressor.IntegrationTests.csproj -p:Platform=x64 --filter "Category!=Network"
```

About three minutes. All tests should pass. The filter leaves out the `Network` tests (`TestVersionChecker`), which read the live version page and fail when it's unreachable or names a newer release. The release build runs the suite with the same filter.

Run one test class:

```powershell
dotnet test MIC_Source\miCompressor.IntegrationTests\miCompressor.IntegrationTests.csproj -p:Platform=x64 --filter "FullyQualifiedName~IcoOutputTests"
```

## Texts and translations

Every text the app shows is in `MIC_Source\miCompressor\lang`: `meta.csv` holds the English and notes for translators, and each language has `<Language>_<code>.csv`, such as `Chinese-Simplified_zh-Hans.csv`. The build runs `lang\build-texts.ps1`, which writes `core\texts\Texts.cs`, adds new texts to each language's file, and embeds the texts in the app. How to add a text is in `lang\practice.md`.

Use a text as `{x:Bind core:Texts.Name}` in XAML or `Texts.Name` in code, with `string.Format` if it has a `{0}`. `TextsTests` checks the translations. Don't bind a text that code also sets in a constructor, as the binding runs later and overwrites it. A `ContentDialog` needs `Language = AppLanguage.Shown`, or Chinese characters in it come from mixed fonts.

To add a language: add `<Language>_<code>.csv` to `lang` with the header `"Key","English","Translation","Verified by human","Notes"` (the build fills in the rows), a menu item in `EmptyFilesView.xaml`, a `<Resource>` in `Package.appxmanifest`, the language in `TextsTests.Languages`, and a link in `lang\README.md`.

### Checking that a language's texts fit

After adding or changing translations, run the text check for that language on the native AOT publish (see Gotchas for the publish command):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .claude\skills\run-mass-image-compressor\lang-check.ps1 -Language de -Exe <publish folder>\Mass Image Compressor.exe
```

About ten minutes. Add `-Runs batch` to run only the batch part, a few minutes: enough after changing only a text shown while or after compressing, such as a warning. It drives the app through the same list of states every time: every choice of every dropdown, every menu and dropdown list open, the dialogs, notes and errors it can reach, Preview, Edit, the watermark dialog, and a batch from start to done. In every state the app itself (`ui\common\TextFitCheck.cs`, on only when the driver sets `MIC_TEXT_FIT_LOG`) compares each text from `meta.csv` with the space it's shown in: its own box, cut to what its containers leave visible, including a container wider than the space its parent gave it (such as a centered row of links wider than its grid column). The report lists each cut-off text with its key, the width it needs and has, and the state it was found in; it's also written to `%TEMP%\mic-driver\lang-check-<language>.txt`. Screenshots of the main states go to `%TEMP%\mic-driver\shots\<language>-*.png`: look through them as well, for text that fits but reads badly. A `screen:` shot covers only the window's area, while an open dropdown list can extend past the window's edge: a list that looks cut at the window's edge may not be, so check such a list with a full-screen capture. Not covered: tooltips, the Store version's dialogs, and dragging.

Run it for `en` too: a text cut off in English as well is a layout problem, not the translation's. Looking at screenshots alone misses these: a closed dropdown with its longest choice selected, or a check box cut by the panel's edge, are easy to pass over, and UI Automation can't see a closed dropdown's text at all.

## Gotchas

- **The published app is native AOT, and this build isn't.** WinUI casts and `{Binding}` can fail only there. Before calling a UI change done, publish with `-r win-x64 --self-contained true -p:WindowsPackageType=None -p:GenerateAppxPackageOnBuild=false -o <folder>` and pass that exe with `-Exe`. Linking needs `vswhere.exe` on the PATH (`C:\Program Files (x86)\Microsoft Visual Studio\Installer`).
- **Dragging can't be driven.** A left mouse press sent with `mouse_event` made VS Code take the foreground instead of reaching the app, so it could land in the user's editor. The driver has no drag step for that reason. Check the Edit screen's crop box and handles by hand.
- **Compress overwrites the user's saved settings.** The app saves to `%LOCALAPPDATA%\miCompressor\user_config\` when Compress is clicked, and the running app shares that folder with any other build. The driver backs it up to `<OutDir>\user_config.backup` and restores it after every run. If the driver is killed mid-run, restore from that backup by hand.
- **Don't hand-edit `SavedOutputSettings.json` with a tool that decodes escapes.** `Value` is JSON inside a string, with literal `"` quotes. If they're decoded, the file breaks and the app silently starts with default settings. Use `-SavedFormat`.
- **Output goes next to the input by default**, in a `Compressed` folder. That's why the sample is copied out of the repo first. Passing a repo path to `-ImagePath` and compressing writes into the repo.
- **Never compress real files with `location:Replace Original (Lose Original)`.** It overwrites them. Selecting it also resets the format to Keep Same and disables the format dropdown, so `format:` then fails.
- **`IsShown` means on screen.** A collapsed control leaves the UI Automation tree, but a control scrolled out of the settings panel also reads as hidden. For example, turning Metadata copy on pushes Apply Watermark out of view, so `state` reports it as `False`. Confirm with a screenshot.
- **The run takes over the desktop for a moment.** A window opens, `menu` moves the real mouse and right-clicks, and `screen` brings the app forward. A `screen` shot also captures anything showing around the window's edges.
- **The first launch on a machine adds a Send To shortcut** pointing at whichever exe ran. If one already exists, it's left alone.
- **`move:` or `resize:` as the first step can fail with "Unsupported Pattern"** while the window is still settling. Start with `sleep:3`.
- **Don't cut the driver's output short** (`| Select-Object -First n`): that stops the driver before it closes the app and restores the saved settings. Filter with `Select-String` instead.
- **A dialog's buttons aren't in the window's UI Automation tree**, so `click:` can't reach them. `key:Esc` closes a dialog, except the watermark dialog, whose focused path box takes the key. Never use `click:Close`: it finds the window's own Close button.
- **`click:` by name skips controls scrolled out of view**, by id it doesn't. The watermark check box is `click:ApplyWatermarkCheckBox`, as at the default window size it's below the settings panel's fold.
- **The automation id `FoderPathTextBox` is spelled that way** in the app. Search for that spelling.
- **Adding a file switches Save at to Specify Output Folder**, with `<input folder>\Compressed` filled in. The driver always adds its input, so pick `location:'Compressed' Folder In Selected Folder` to show the default.
- **The text part of every number box has the id `InputBox`**, so use `number:<id>:<text>` with the number box's own id instead of `type:InputBox:`.

## Troubleshooting

- **`MakeAppx : error : ... error C00CE018: App manifest validation error ... Line 2, Column 2, Reason: Text is not allowed in the context of element '...Package'`**: this comes from a Release `dotnet build` or `dotnet test` without `-p:GenerateAppxPackageOnBuild=false`. The exe is built before this step, so it may still run, but no package is produced. The cause hasn't been found.
- **`App not built: <path>`**: run the build command above.
- **`Format dropdown is disabled (Replace Original is selected)`**: pick another location first with `location:Specify Output Folder`.
