<div>
  <img src="https://raw.githubusercontent.com/Cognirush-Labs-LLP/icompress-win/main/MIC_Source/miCompressor/Assets/mic512.png" alt="Mass Image Compressor Logo" width="128" />
  <a href="https://sourceforge.net/projects/icompress/">
    <img src="https://mic.cognirush.com/wp-content/uploads/2024/08/oss-open-source-excellence-sf.svg" alt="Award Badge" width="128" align="right"/>
  </a>
</div>

# Mass Image Compressor

Mass Image Compressor is a fast, lightweight batch image processing tool that compresses, resizes, watermark and converts images to popular formats like JPEG XL, WebP, AVIF, JPEG, PNG, and GIF — reducing file size while preserving quality.
This official source code of modern version of Mass Image Compressor redesigned with a modern WinUI 3 interface and built on .NET 10 for Windows 10 and 11. This project is originally hosted on  [SourceForge.net](https://sourceforge.net/projects/icompress/) and we still maintain it on SourceForge. Github repo also maintains exact same source code and it helps us support distribution channels such as Winget.

Project website: https://mic.cognirush.com/windows/



## Download and Install

### Windows 10 and above, Windows Server 2019 and above
This project releases Installer and Portable (no installation required) packages on [SourceForge.net](https://sourceforge.net/projects/icompress/) and [Github](https://github.com/Cognirush-Labs-LLP/icompress-win/).

> **Download the free version only from official sources:** [GitHub](https://github.com/Cognirush-Labs-LLP/icompress-win/releases/latest), [SourceForge](https://sourceforge.net/projects/icompress/) or winget. The free version is not code-signed, because signing certificates are too expensive for this project, so Windows cannot confirm that a copy really came from us and may show a warning when you run it. If you would like to support the project financially, the best way is to get the signed version from the [Microsoft Store](https://apps.microsoft.com/detail/9NF6R54S63L3?cid=git).

*Other options,*

#### Option 2: Winget 

You can use winget method to install the same build (released on github) with below command. 

```bash
winget source update
winget install --id=Cognirush.MassImageCompressor -e
```

More details [here](https://mic.cognirush.com/install-via-winget/)

#### Option 3: Use Microsoft Store
Get signed installer from [Microsoft Store](https://apps.microsoft.com/detail/9NF6R54S63L3?cid=git) (one-time purchase to support the project). You get auto-update feature and Windows security is cool with it as the installer is signed. Store build has no other extra features, it is created from the same source.

<a href="https://apps.microsoft.com/detail/9NF6R54S63L3?cid=git">
	<img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200"/>
</a>

### Related software (not this source repository) 
We have built Mass Image Compressor for other platforms too. Each is a separate project with its own source and distribution.

#### Windows 7, 8.x (v3.3.3)
Mass Image Compressor 3.x is old version that supports Windows 7 and 8. It is available from our [SourceForge project](https://sourceforge.net/projects/icompress/). Source (GPLv3) is in its [SVN repo](https://sourceforge.net/p/icompress/code/HEAD/tree/). Version 3 is no longer actively maintained.

#### macOS 13+
Written in Swift by us, closed source at present. Get it from the [Mac App Store](https://apps.apple.com/app/apple-store/id6670366523?pt=127286138&ct=WindowsGit&mt=8).

#### Web app (PWA)
Works on Android and in browsers (iOS/iPadOS in testing). Live at [massimg.com](https://massimg.com), source (AGPLv3) at [massimg-web](https://github.com/Cognirush-Labs-LLP/massimg-web).

---

## Features

- Compress multiple folders and files in one go (including optional subfolders)
- Seamless Windows Explorer integration via the "Send To" menu (enabled if application is launched atleast once)
- Advanced metadata copy settings (EXIF, XMP, IPTC) with filtering (e.g., strip GPS, serial numbers)
- Full support for **Animated Images** (GIF, PNG, WebP)
- Output to modern formats like **JPEG XL**, **WebP** and **AVIF**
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
- Watermark Image (v4.1.0 and above)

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

Other tools & credits used during development:
- [Font Awesome](https://fontawesome.com/) - Used free fonts for emojies
- [Signature Edits](https://www.signatureedits.com/) - For RAW image testing and screenshots.
- [Krita](https://krita.org/en/) - Used for graphics editing (screenshots etc.)
- [Paint.NET](https://www.getpaint.net/) - Used for graphics editing 


---


## Community & Feedback

We're collecting feedback during this rewrite phase. Join the discussion or report issues to help stabilize the new generation of Mass Image Compressor. If you have a functional feedback, provide it [here](https://mic.cognirush.com/mass-image-compressor-for-windows/).

You can also create an issue/request on Github (public) or contact our support https://mic.cognirush.com/contact-us/ (private). 

---
## Support Development

If you find this project helpful, consider supporting its development. Test, Report Bugs, or just share it with friends!

Please read [LICENSE](./LICENSE) and [NOTICE.txt](./NOTICE.txt). If you're sharing a custom build, just make sure to remove the Cognirush Labs support email or contact links, otherwise folks might email/contact me about something I didn't build, and I won't be able to help (or worse, give them the wrong advice). Appreciate the understanding!

---
Have a great image compression today! 
