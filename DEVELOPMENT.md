# Development

In the following, the technology, the setup and the structure of the QR Code Generator are described. The last sections explain the dependencies, the publication and the known limits. The use of the app is described in the [README](README.md).

## Technology

The app is written in C# with Blazor WebAssembly on .NET 10 and runs entirely in the browser. The logic lies in a class library without user interface, the user interface in a Blazor project that uses it. This serves testability, maintainability and reusability, because the logic can be tested without a browser.

Blazor does everything in C# except three things, which are done in `wwwroot/js/qr-generator.js`: saving a file, writing to the clipboard and using the local storage of the browser. The script gets a fingerprint in its file name, like the files of Blazor itself. Printing calls the function `print` of the browser directly, what is printed is decided by the print rules in `app.css`.

## Setup and tests

The .NET 10 SDK is needed, in the version from `global.json` or a newer patch of it. The build on GitHub uses the same version. The app is started locally with:

```bash
dotnet run --project src/QrGenerator.Web
```

The shared style is loaded from GitHub Pages, so the app needs an internet connection to look right. Without it, the app works, but shows the default style of the browser.

The tests are run with:

```bash
dotnet test QrGenerator.slnx
```

The tests of QrGenerator.Core read every code back with ZXing.Net, the library behind many scanner apps. No character set is given to ZXing, so it has to find out the encoding itself, as a phone does. Thus, the tests check that a scanner reads exactly the given text, including umlauts and emojis. The PNG files are decoded by a small reader in the tests and then read with ZXing as well.

The tests of QrGenerator.Web render the page with bUnit, fill in the fields, click the buttons and take the saved files, the copied image, the copied link and the stored settings from the calls of the script.

## Structure

```
src/
  QrGenerator.Core/           logic only, no user interface
    Content/                  the kinds of content, the text stored in the code, file names
    Rendering/                modules of the code, settings, colors, SVG and PNG
  QrGenerator.Web/            Blazor WebAssembly user interface
    Content/                  input fields of the kinds of content
    Settings/                 input fields of the settings
    Downloads/                saving a file through the script
    Printing/                 opening the print dialog
    Sharing/                  share link, settings as named values and clipboard
    Storage/                  remembered settings in the browser
    Messages/                 texts below the code
    Layout/, Pages/           page frame and start page
    wwwroot/                  own styles, the script and index.html
tests/
  QrGenerator.Core.Tests/     xUnit tests, every code is read back with ZXing
  QrGenerator.Web.Tests/      bUnit tests that use the page like a user
.github/workflows/            runs the tests, then publishes the app to GitHub Pages
```

The folders of QrGenerator.Core share the namespace `QrGenerator.Core`, because the classes are always used together. In QrGenerator.Web, every folder is its own namespace.

## Content of the codes

The content of a code is a plain text, and phones recognize its kind by the format. Table 1 shows the format of each kind.

*Table 1: Formats of the content*

| Kind | Format | Example |
|---|---|---|
| Link | the address, with `https://` if it has no scheme | `https://example.com` |
| Text | the text as UTF-8 | `Hello` |
| WiFi | format of the ZXing project | `WIFI:T:WPA;S:Home;P:secret;;` |
| Contact | vCard 3.0 with CRLF | `BEGIN:VCARD` … `END:VCARD` |
| Email | mailto link | `mailto:info@example.com?subject=Hello` |
| Phone | tel link | `tel:+4930123456` |
| SMS | SMSTO format | `SMSTO:+491701234567:text` |
| Location | geo link | `geo:52.5163,13.3777` |

## Share link and stored settings

The share link holds the kind of content and its inputs after the `#`, followed by the settings, for example `…/#wifi?ssid=Home&security=Wpa&hidden=0&password=secret&ecc=M&raise=1&zone=4…`. Every value has a name, so an old link still works when the app gets a new input, and a missing or invalid value gets its default.

The remembered settings use the same format for the settings alone, under the key `qr-generator.settings` in the local storage. The settings of a shared link win over the remembered ones and are only stored when the user changes a setting afterwards.

## Dependencies

Table 2 lists the dependencies.

*Table 2: Dependencies*

| Dependency | Version | Use | License |
|---|---|---|---|
| [QRCoder](https://github.com/codebude/QRCoder) | 1.9.0 | calculates the modules of the code | MIT |
| [ZXing.Net](https://github.com/micjahn/ZXing.Net) | 0.16.11 | reads the codes back, only in the tests | Apache 2.0 |
| xUnit, bUnit | 2.9.3, 2.15.2 | tests | Apache 2.0, MIT |
| [Terminal style](https://github.com/yannick-korff/terminal-style) | v1 | shared look of the apps | MIT |

The terminal style is also used by [RF EMC Calc](https://github.com/yannick-korff/rf-emc-calc) and [PDF Merger](https://github.com/yannick-korff/pdf-merger). `index.html` loads it from a fixed address before the own `app.css`, which only holds what no other app needs. A change of the shared style reaches the app without a new build, after up to 10 minutes. The rules for such changes are described in the README of the terminal style.

## Publication

Every push to the branch main runs the tests. If all tests pass, the app is built and published to GitHub Pages. Pull requests are tested, but not published. The workflow is defined in `.github/workflows/pages.yml`.

For the first publication, GitHub Pages has to be enabled once in the repository under **Settings → Pages → Source: GitHub Actions**.

## Known limits

- **Speed:** .NET runs interpreted in WebAssembly. A code with 2000 bytes takes about 0.3 s in the published app, so the page only calculates the code after a pause in typing. Compiling ahead of time (AOT) would be faster, but makes the download considerably larger and needs the WebAssembly workload in the build, which is not justified for this delay.
- **Look:** No test checks the look. The bUnit tests only check classes and texts, so a change of `app.css` or of the shared style is checked in the browser.
