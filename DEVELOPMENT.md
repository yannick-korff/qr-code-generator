# Development

In the following, the technology, the setup and the structure of the QR Code Generator are described. The last sections explain the dependencies, the publication and the known limits. The use of the app is described in the [README](README.md).

## Technology

The app is written in C# with Blazor WebAssembly on .NET 10 and runs entirely in the browser. The logic lies in a class library without user interface, the user interface in a Blazor project that uses it. This serves testability, maintainability and reusability, because the logic can be tested without a browser.

Blazor does everything in C# except four things, which are done in `wwwroot/js/qr-generator.js`: saving and sharing a file, writing to the clipboard, using the local storage of the browser and drawing a logo into a PNG. C# cannot decode images in WebAssembly, so the browser draws the logo on a canvas, both for the saved PNG and for the image that is read back. For the logo border, the script `logoOpacity` also measures the highest opacity of the logo over each module of its area, with 8 × 8 samples per module. The script gets a fingerprint in its file name, like the files of Blazor itself. Printing calls the function `print` of the browser directly, what is printed is decided by the print rules in `app.css`.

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

The tests of QrGenerator.Core read every code back with ZXing.Net, the library behind many scanner apps, through the same `CodeReader` that the app uses for the logo check. For the logo, they also cover the worst case: a completely dark logo area of every logo size is still read, also with each logo border around it. No character set is given to ZXing, so it has to find out the encoding itself, as a phone does. Thus, the tests check that a scanner reads exactly the given text, including umlauts and emojis. The PNG files are decoded by a small reader in the tests and then read with ZXing as well.

The tests of QrGenerator.Web render the page with bUnit, fill in the fields, click the buttons and take the saved files, the copied image, the copied link and the stored settings from the calls of the script.

## Structure

```
src/
  QrGenerator.Core/           logic only, no user interface
    Content/                  the kinds of content, the text stored in the code, file names
    Logos/                    logo, its area and border in the code, reading a code back
    Rendering/                modules of the code, settings, colors, SVG and PNG
  QrGenerator.Web/            Blazor WebAssembly user interface
    Content/                  input fields of the kinds of content
    Settings/                 input fields of the settings
    Downloads/                saving a file through the script
    Logos/                    drawing and measuring the logo through the script, result of the check
    Printing/                 opening the print dialog
    Sharing/                  share link, settings as named values, clipboard and share menu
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

The fields of a contact are listed once in `ContactField.All`, each with its name in the link, its vCard property and its position in a property with several parts like N or ADR. The form, the vCard and the share link are built from this list, so a new field is one line there. A test checks that every field reaches the vCard and that no two fields share a name or a position.

## Share link and stored settings

The share link is created by the button `copy link`, while `share` hands the PNG to the share menu of the system. It holds the kind of content and its inputs after the `#`, followed by the settings, for example `…/#wifi?ssid=Home&security=Wpa&hidden=0&password=secret&ecc=M&raise=1&zone=4…`. Every value has a name, so an old link still works when the app gets a new input, and a missing or invalid value gets its default. A contact only writes its filled fields. The names of the first contact form, like `phone` or `city`, are still read and go to the mobile number and the work address.

The remembered settings use the same format for the settings alone, under the key `qr-generator.settings` in the local storage. The settings of a shared link win over the remembered ones and are only stored when the user changes a setting afterwards.

The logo is stored as a data URI under the key `qr-generator.logo`. It is not part of the share link, and the page does not add a remembered logo to a shared link, so a link shows the same code for everybody. The size of the logo is a setting with the key `logoSize`, the width of its border one with the key `logoBorder`.

## Dependencies

Table 2 lists the dependencies.

*Table 2: Dependencies*

| Dependency | Version | Use | License |
|---|---|---|---|
| [QRCoder](https://github.com/codebude/QRCoder) | 1.9.0 | calculates the modules of the code | MIT |
| [ZXing.Net](https://github.com/micjahn/ZXing.Net) | 0.16.11 | reads a code with a logo back, in the app and in the tests | Apache 2.0 |
| xUnit, bUnit | 2.9.3, 2.15.2 | tests | Apache 2.0, MIT |
| [Terminal style](https://github.com/yannick-korff/terminal-style) | v1 | shared look of the apps | MIT |

ZXing is marked as trimmable in `QrGenerator.Web.csproj`, so only its QR code reader is published. This reduces it from about 230 KB to about 30 KB of compressed download.

The terminal style is also used by [RF EMC Calc](https://github.com/yannick-korff/rf-emc-calc) and [PDF Merger](https://github.com/yannick-korff/pdf-merger). `index.html` loads it from a fixed address before the own `app.css`, which only holds what no other app needs. A change of the shared style reaches the app without a new build, after up to 10 minutes. The rules for such changes are described in the README of the terminal style.

## Publication

Every push to the branch main runs the tests. If all tests pass, the app is built and published to GitHub Pages. Pull requests are tested, but not published. The workflow is defined in `.github/workflows/pages.yml`.

For the first publication, GitHub Pages has to be enabled once in the repository under **Settings → Pages → Source: GitHub Actions**.

## Known limits

- **Speed:** .NET runs interpreted in WebAssembly. A code with 2000 bytes takes about 0.3 s in the published app, so the page only calculates the code after a pause in typing. Compiling ahead of time (AOT) would be faster, but makes the download considerably larger and needs the WebAssembly workload in the build, which is not justified for this delay.
- **Logo check:** The check reads the code with ZXing. Other scanner apps can be less tolerant, so the README advises to scan a code with a logo with a phone. If the browser cannot draw the logo on the canvas, the page reports that the code was not checked.
- **Logo border:** A module counts as covered if a pixel of the logo over it is at least half opaque (`LogoBorder.CoveringOpacity`). Around these modules, the modules within the border width are drawn light, in a round neighborhood, except the function patterns (finders with separators, format and version information, timing and alignment patterns, `FunctionPatterns`). The border is narrowed as long as the cleared modules and the modules that the logo touches at all are more than the square of the largest logo size (`LogoBorder.Draw`). The tests read a completely dark square and round logo with every size and border back, in the fullest code of 13 versions from 1 to 40. This rule counts modules, not codewords, so it is a rule of thumb that the tests confirm, not a proof. The measurement needs the browser, so the code is first shown without the border and drawn again a moment later. It is kept per logo and area size, and the drawn border is kept while only the colors, the quiet zone or the sizes of the files change.
- **Share menu:** The browser only opens it right after a click. With a logo, the PNG is drawn first, and a strict browser could then refuse the menu. The page reports this and points to `copy png`. The share menu has only been checked in the tests and with a replaced `navigator.share`, not on a phone.
- **Look:** No test checks the look. The bUnit tests only check classes and texts, so a change of `app.css` or of the shared style is checked in the browser.
