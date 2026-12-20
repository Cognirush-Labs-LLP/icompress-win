# Help translate Mass Image Compressor

Thank you for helping! Every text in the app is in a spreadsheet file (CSV). You only need a spreadsheet app, such as Excel, LibreOffice Calc or Google Sheets.

## Files

| Language | File |
|---|---|
| Chinese (Simplified) | [Chinese-Simplified_zh-Hans.csv](https://github.com/Cognirush-Labs-LLP/icompress-win/blob/main/MIC_Source/miCompressor/lang/Chinese-Simplified_zh-Hans.csv) |
| French | [French_fr.csv](https://github.com/Cognirush-Labs-LLP/icompress-win/blob/main/MIC_Source/miCompressor/lang/French_fr.csv) |
| German | [German_de.csv](https://github.com/Cognirush-Labs-LLP/icompress-win/blob/main/MIC_Source/miCompressor/lang/German_de.csv) |
| Japanese | [Japanese_ja.csv](https://github.com/Cognirush-Labs-LLP/icompress-win/blob/main/MIC_Source/miCompressor/lang/Japanese_ja.csv) |
| Portuguese (Brazil) | [Portuguese-Brazil_pt-BR.csv](https://github.com/Cognirush-Labs-LLP/icompress-win/blob/main/MIC_Source/miCompressor/lang/Portuguese-Brazil_pt-BR.csv) |
| Russian | [Russian_ru.csv](https://github.com/Cognirush-Labs-LLP/icompress-win/blob/main/MIC_Source/miCompressor/lang/Russian_ru.csv) |
| A new language | [meta.csv](https://github.com/Cognirush-Labs-LLP/icompress-win/blob/main/MIC_Source/miCompressor/lang/meta.csv) |

Open the link, then click the download button (the arrow at the top right of the file).

## How to translate

1. Open the file in your spreadsheet app.
2. Each row is one text. **English** is the text in the app, **Translation** is where yours goes, and **Notes** says where the text appears and what to keep. Change only the **Translation** and **Verified by human** columns.
   - **Verified by human** says whether a person who knows the language has read the translation and found it right. Put `yes` on each row you write or check yourself, even if you used AI or a translation tool to start it. A row marked `no` still needs checking.
   - For a new language, use `meta.csv`, add the columns **Translation** and **Verified by human** after **English**, and tell us which language it is.
3. Keep what the notes ask you to keep, such as `{0}` (the app puts a number or name there), spaces at the start or end, and line breaks.
4. Leave a cell empty if you're not sure. The app then shows that text in English.
5. Save the file. We recommend **CSV UTF-8**, so that the letters of your language aren't lost, but if you email it to us, any spreadsheet file is fine.
   - In Excel, choose *File > Save As* and the type *CSV UTF-8 (Comma delimited)*.
   - Excel can turn a text that starts with `-`, such as `- none -`, into `#NAME?`. Check those cells before you save.

## Send it to us

- **By email:** send the file to support@cognirush.com, and tell us the language.
- **On GitHub:** replace the file in this folder and open a pull request.

## Your agreement

By sending us a translation, by email or pull request, you agree that:

- you wrote it, or you have the right to give it to us;
- Cognirush Labs LLP, the original author of the app, may use, change, publish and license it, under any license, including open-source and commercial ones, and may change the app's license at any time;
- you claim no ownership of the translation in the app, and no payment for it.

On GitHub, our [Contributor License Agreement](https://github.com/Cognirush-Labs-LLP/icompress-win/blob/main/CLA.md) also applies. A bot asks you to sign it on your first pull request.
