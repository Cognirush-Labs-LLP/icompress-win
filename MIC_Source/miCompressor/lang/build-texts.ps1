<#
.SYNOPSIS
Turns the texts in this folder into the app's resources. The project runs it before every build in which a .csv file here has changed.

.DESCRIPTION
meta.csv holds every text in English, with notes for translators. Each language has its own file, named <Language name>_<language code>.csv.
This script:
- writes core\texts\Texts.cs, with one property per text, so that the app can't use a text that doesn't exist
- brings each language's file up to date with meta.csv: it adds new texts with an empty translation, removes deleted ones, updates English and notes, and keeps every translation and its "Verified by human" (yes or no)
- writes the .resx files that the build embeds in the app, to the folder given by -Out. An empty translation is left out, so the app shows the English text.
#>
param([Parameter(Mandatory)][string]$Out)
$ErrorActionPreference = 'Stop'

$utf8 = New-Object Text.UTF8Encoding($true) # with a byte order mark, so that Excel reads the file as UTF-8
function Write-IfChanged($path, $text) {
    $text = $text -replace "`r?`n", "`r`n"
    if ((Test-Path $path) -and [IO.File]::ReadAllText($path) -ceq $text) { return }
    [IO.File]::WriteAllText($path, $text, $utf8)
}
function Write-Resx($path, $texts) {
    $lines = foreach ($t in $texts) { "  <data name=`"$($t.Key)`" xml:space=`"preserve`"><value>$([Security.SecurityElement]::Escape($t.Value))</value></data>" }
    Write-IfChanged $path ("<?xml version=`"1.0`" encoding=`"utf-8`"?>`n<root>`n" +
        "  <resheader name=`"resmimetype`"><value>text/microsoft-resx</value></resheader>`n" +
        "  <resheader name=`"version`"><value>2.0</value></resheader>`n" +
        "  <resheader name=`"reader`"><value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>`n" +
        "  <resheader name=`"writer`"><value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value></resheader>`n" +
        ($lines -join "`n") + "`n</root>`n")
}

$meta = @(Import-Csv (Join-Path $PSScriptRoot 'meta.csv') -Encoding UTF8)
$seen = @{}
foreach ($t in $meta) {
    if ($t.Key -notmatch '^[A-Za-z][A-Za-z0-9]*$') { throw "meta.csv: '$($t.Key)' can't be a key. Use letters and digits, starting with a letter." }
    if ($seen.ContainsKey($t.Key)) { throw "meta.csv: '$($t.Key)' is there twice." }
    if (-not $t.English) { throw "meta.csv: '$($t.Key)' has no English text." }
    $seen[$t.Key] = $true
}

$properties = foreach ($t in $meta) { "    public static string $($t.Key) => Get();" }
Write-IfChanged (Join-Path $PSScriptRoot '..\core\texts\Texts.cs') (@'
// Written by lang\build-texts.ps1 from lang\meta.csv. Edit meta.csv instead, as lang\practice.md says: the build overwrites this file.
using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace miCompressor.core;

/// <summary>
/// Every text the app shows, under its key in lang\meta.csv. A text missing from a translation is shown in English.
/// </summary>
public static class Texts
{
    private static readonly ResourceManager s_resources = new("miCompressor.core.Texts", typeof(Texts).Assembly);

    private static string Get([CallerMemberName] string key = "") => s_resources.GetString(key, CultureInfo.CurrentUICulture) ?? key;


'@ + ($properties -join "`n") + "`n}`n")

New-Item -ItemType Directory -Force $Out | Out-Null
Get-ChildItem $Out -Filter '*.resx' | Remove-Item # a language whose file was deleted
Write-Resx (Join-Path $Out 'Texts.resx') ($meta | ForEach-Object { @{ Key = $_.Key; Value = $_.English } })

foreach ($file in Get-ChildItem $PSScriptRoot -Filter '*_*.csv') {
    $code = $file.BaseName.Substring($file.BaseName.LastIndexOf('_') + 1)
    $null = [Globalization.CultureInfo]::GetCultureInfo($code) # fails the build on a file name without a real language code
    $old = @{}
    foreach ($row in Import-Csv $file.FullName -Encoding UTF8) { $old[$row.Key] = $row }

    $rows = foreach ($t in $meta) {
        [pscustomobject][ordered]@{ Key = $t.Key; English = $t.English; Translation = "$($old[$t.Key].Translation)"; 'Verified by human' = "$($old[$t.Key].'Verified by human')"; Notes = $t.Notes }
    }
    Write-IfChanged $file.FullName ((($rows | ConvertTo-Csv -NoTypeInformation) -join "`n") + "`n")

    $translated = @($rows | Where-Object { $_.Translation.Trim() } | ForEach-Object { @{ Key = $_.Key; Value = $_.Translation } })
    Write-Resx (Join-Path $Out "Texts.$code.resx") $translated
    Write-Output "Texts: $($file.Name) has $($translated.Count) of $($meta.Count) translated."
}
