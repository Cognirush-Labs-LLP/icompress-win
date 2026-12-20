<div>
  <img src="https://raw.githubusercontent.com/Cognirush-Labs-LLP/icompress-win/main/MIC_Source/miCompressor/Assets/mic512.png" alt="Mass Image Compressor Logo" width="128" />
  <a href="https://sourceforge.net/projects/icompress/">
    <img src="https://mic.cognirush.com/wp-content/uploads/2024/08/oss-open-source-excellence-sf.svg" alt="Award Badge" width="128" align="right"/>
  </a>
</div>

# Mass Image Compressor

Mass Image Compressor is a fast, lightweight batch image processing tool that compresses, resizes, watermark and converts images to popular formats like JPEG XL, WebP, AVIF, JPEG, PNG, and GIF, reducing file size while preserving best-in-class quality. 
This official source code of modern version of Mass Image Compressor redesigned with a modern WinUI 3 interface and built on .NET 10 for Windows 10 and 11. This project is originally hosted on  [SourceForge.net](https://sourceforge.net/projects/icompress/) and we still maintain it on SourceForge. Github repo also maintains exact same source code and it helps us support distribution channels such as Winget.

Project website: https://mic.cognirush.com/windows/

## Download and Install

For Windows 10 and above, Windows Server 2019 and above.

### Option 1: Installer or portable (free)
Download from [GitHub](https://github.com/Cognirush-Labs-LLP/icompress-win/releases/latest) or [SourceForge](https://sourceforge.net/projects/icompress/). The portable version needs no installation.

### Option 2: winget (free)
Installs the same build that we release on GitHub. More details [here](https://mic.cognirush.com/install-via-winget/).

```bash
winget source update
winget install --id=Cognirush.MassImageCompressor -e
```

### Option 3: Microsoft Store (one-time purchase)
The best way to support the project financially. The Store version is signed and updates automatically. It is built from the same source and has **no extra features**.

<a href="https://apps.microsoft.com/detail/9NF6R54S63L3?cid=git">
	<img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200"/>
</a>

> **Download the free version only from the official sources above.** It is not code-signed, because signing certificates are too expensive for this project, so Windows cannot confirm that a copy really came from us and may show a warning when you run it.

### Other platforms
These are separate projects, not built from this repository.

- **Windows 7, 8.x:** version 3.3.3 on [SourceForge](https://sourceforge.net/projects/icompress/), no longer maintained ([source](https://sourceforge.net/p/icompress/code/HEAD/tree/), GPLv3)
- **macOS 13+:** [Mac App Store](https://apps.apple.com/app/apple-store/id6670366523?pt=127286138&ct=WindowsGit&mt=8) (closed source)
- **Android, iOS and browsers:** web app at [massimg.com](https://massimg.com) ([source](https://github.com/Cognirush-Labs-LLP/massimg-web), AGPLv3)

---

## Features

- Compress multiple folders and files in one go (including optional subfolders)
- Advanced metadata copy settings (EXIF, XMP, IPTC) with filtering (e.g., strip GPS, serial numbers)
- Full support for **Animated Images** (GIF, PNG, WebP, JPEG XL)
- Output to modern formats like **JPEG XL**, **WebP** and **AVIF**, as well as JPEG, PNG, GIF and ICO
- Create windows icon file from a jpeg/png
- **Crop and rotate** individual images before compressing
- Regex filters for filenames and size-based exclusions
- Suffix/Prefix options and filename text replacement for output files
- Powerful Preview UI with pixel-level image comparison (`CTRL + T`)
- Robust and faster **RAW image support**
- Multiple flexible output destination modes:
  - Replace original files
  - Output to specific folder
  - Store next to original with suffix/prefix
  - Inside a `Compressed` subfolder
- Flexible resizing:
  - By percentage
  - Long edge, fixed width/height
  - Frame-based for print or responsive image sets (1x/2x/3x)
- Watermark Image
- Skip images that already exist in the output folder
- Large batches adapt to available memory
- Available in English, 简体中文 (Simplified Chinese), 日本語 (Japanese), Deutsch (German), Français (French), Русский (Russian) and Português do Brasil (Portuguese, Brazil)

---
## Screenshots

See `screenshots` directory if you cannot view below images. 

<div style="display: flex; flex-wrap: wrap; gap: 10px;">
  <a href="screenshots/4.3.0/batch-folder.png">
    <img src="https://raw.githubusercontent.com/Cognirush-Labs-LLP/icompress-win/main/screenshots/4.3.0/batch-folder.png" alt="Folder with sub-folders and filters in the compression list" width="300"/>
  </a>
  <a href="screenshots/4.3.0/preview-jpg.png">
    <img src="https://raw.githubusercontent.com/Cognirush-Labs-LLP/icompress-win/main/screenshots/4.3.0/preview-jpg.png" alt="Compression preview: 9.64 MB photo reduced to 371.79 KB" width="300"/>
  </a>
  <a href="screenshots/4.3.0/edit-crop.png">
    <img src="https://raw.githubusercontent.com/Cognirush-Labs-LLP/icompress-win/main/screenshots/4.3.0/edit-crop.png" alt="Crop and rotate" width="300"/>
  </a>
  <a href="screenshots/4.3.0/watermark-settings.png">
    <img src="https://raw.githubusercontent.com/Cognirush-Labs-LLP/icompress-win/main/screenshots/4.3.0/watermark-settings.png" alt="Watermark settings" width="300"/>
  </a>
</div>

---
## Built With & Credits

This project makes use of the following libraries and tools:

- [Magick.NET](https://github.com/dlemstra/Magick.NET) - Image conversion & manipulation, this is a .NET port of [ImageMagick](https://github.com/ImageMagick/ImageMagick)
- [ExifTool](https://exiftool.org) - Metadata reading and writing
- [APNG Optimizer](https://sourceforge.net/projects/apng/files/APNG_Optimizer/) - Optimization for animated PNGs
- [OxiPNG](https://github.com/shssoichiro/oxipng) - PNG compression
- [Serilog](https://github.com/serilog/serilog) - Flexible logging infrastructure
- [Gifsicle](https://www.lcdf.org/gifsicle/) - Editing and creating GIF images
- [pngquant](https://pngquant.org/) - For compressing PNGs with lesser colors
- [Inno Setup](https://jrsoftware.org/isinfo.php) - For install setup binary
- [Font Awesome](https://fontawesome.com/) - Icon fonts

---


If you have functional feedback, provide it [here](https://mic.cognirush.com/mass-image-compressor-for-windows/).

You can also create an issue/request on Github (public) or contact our support https://mic.cognirush.com/contact-us/ (private). 

---
## Support Development

If you find this project helpful, consider supporting its development. Test, Report Bugs, or just share it with friends!
Mass Image Compressor has 18+ years of history improvement. We still find oppurnity for improvment based on feedback from our users - many of them are software developers themselves.  I
Please read [LICENSE](./LICENSE) and [NOTICE.txt](./NOTICE.txt). If you're sharing a custom build, just make sure to remove the Cognirush Labs support email or contact links, otherwise folks might email/contact me about something I didn't build, and I won't be able to help (or worse, give them the wrong advice). Appreciate the understanding!

---
Have a great image compression today! 
