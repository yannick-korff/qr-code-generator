/*
 * The only script of the app. It covers the things that Blazor cannot do on its own:
 * saving a file, the clipboard and the local storage of the browser.
 * Everything else, including the calculation of the code, is done in C#.
 */
(function () {
    /*
     * C# hands over the bytes as a stream, the browser turns them into a Blob
     * in its own memory and saves it through a temporary link. Nothing is sent to a server.
     */
    async function downloadFile(fileName, contentType, streamReference) {
        const buffer = await streamReference.arrayBuffer();
        const blob = new Blob([buffer], { type: contentType });
        const address = URL.createObjectURL(blob);

        const link = document.createElement("a");
        link.href = address;
        link.download = fileName;
        document.body.appendChild(link);
        link.click();
        link.remove();

        // Some browsers only start to save after the click has been handled.
        // The address is therefore released later, and the memory of the Blob with it.
        setTimeout(() => URL.revokeObjectURL(address), 10000);
    }

    async function copyText(text) {
        try {
            await navigator.clipboard.writeText(text);
            return true;
        } catch {
            return false;
        }
    }

    /*
     * The image is handed to the clipboard as a promise. Safari only allows the access during the click,
     * and the bytes from C# arrive a moment later.
     */
    async function copyPng(streamReference) {
        try {
            const image = streamReference.arrayBuffer().then(buffer => new Blob([buffer], { type: "image/png" }));
            await navigator.clipboard.write([new ClipboardItem({ "image/png": image })]);
            return true;
        } catch {
            return false;
        }
    }

    const settingsKey = "qr-generator.settings";

    /*
     * The browser can block the local storage, for example in a private window.
     * The settings are then simply not remembered.
     */
    function loadSettings() {
        try {
            return localStorage.getItem(settingsKey);
        } catch {
            return null;
        }
    }

    function saveSettings(text) {
        try {
            localStorage.setItem(settingsKey, text);
        } catch {
        }
    }

    window.qrGenerator = { downloadFile, copyText, copyPng, loadSettings, saveSettings };
})();
