/*
 * The only script of the app. It covers the things that Blazor cannot do on its own:
 * saving and sharing a file, the clipboard, the local storage of the browser and drawing a logo into the PNG.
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

    /*
     * The share menu of the system, as on a phone. Browsers without it, like Firefox on a computer,
     * report "unsupported". If the user closes the menu, the browser reports an AbortError.
     */
    async function sharePng(fileName, streamReference) {
        const buffer = await streamReference.arrayBuffer();
        const file = new File([buffer], fileName, { type: "image/png" });

        if (!navigator.canShare || !navigator.canShare({ files: [file] })) {
            return "unsupported";
        }

        try {
            await navigator.share({ files: [file] });
            return "shared";
        } catch (error) {
            return error.name === "AbortError" ? "canceled" : "failed";
        }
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
     * and the bytes from C# arrive a moment later. With a logo, the logo is drawn inside the same promise.
     */
    async function copyPng(streamReference, logo) {
        try {
            const image = logo
                ? drawLogo(streamReference, logo, null).then(canvasToBlob)
                : streamReference.arrayBuffer().then(buffer => new Blob([buffer], { type: "image/png" }));
            await navigator.clipboard.write([new ClipboardItem({ "image/png": image })]);
            return true;
        } catch {
            return false;
        }
    }

    /*
     * C# cannot decode images in WebAssembly, so the browser draws the logo into the PNG of C#.
     * The PNG and the logo are drawn as two images. An SVG drawn onto the canvas could lock it in Safari,
     * and the canvas could then not be read anymore.
     */
    function loadImage(source) {
        return new Promise((resolve, reject) => {
            const image = new Image();
            image.onload = () => resolve(image);
            image.onerror = () => reject(new Error("The image could not be loaded."));
            image.src = source;
        });
    }

    /*
     * The logo keeps its proportions inside the square box. An SVG without its own size counts as square.
     * The background is only filled for the check, so a transparent background stays transparent in the file.
     */
    async function drawLogo(streamReference, logo, background) {
        const buffer = await streamReference.arrayBuffer();
        const codeAddress = URL.createObjectURL(new Blob([buffer], { type: "image/png" }));

        try {
            const code = await loadImage(codeAddress);
            const image = await loadImage(logo.dataUri);

            const canvas = document.createElement("canvas");
            canvas.width = code.width;
            canvas.height = code.height;
            const context = canvas.getContext("2d");
            context.imageSmoothingEnabled = false;

            if (background) {
                context.fillStyle = background;
                context.fillRect(0, 0, canvas.width, canvas.height);
            }

            context.drawImage(code, 0, 0);

            const imageWidth = image.naturalWidth || 1;
            const imageHeight = image.naturalHeight || 1;
            const scale = Math.min(logo.size / imageWidth, logo.size / imageHeight);
            const width = imageWidth * scale;
            const height = imageHeight * scale;
            context.imageSmoothingEnabled = true;
            context.drawImage(image, logo.x + (logo.size - width) / 2, logo.y + (logo.size - height) / 2, width, height);
            return canvas;
        } finally {
            URL.revokeObjectURL(codeAddress);
        }
    }

    function canvasToBlob(canvas) {
        return new Promise(resolve => canvas.toBlob(resolve, "image/png"));
    }

    async function pngWithLogo(streamReference, logo) {
        const canvas = await drawLogo(streamReference, logo, null);
        const blob = await canvasToBlob(canvas);
        return new Uint8Array(await blob.arrayBuffer());
    }

    /*
     * One gray value per pixel, as the eye sees the brightness. C# reads the code back from it.
     */
    async function grayWithLogo(streamReference, logo, background) {
        const canvas = await drawLogo(streamReference, logo, background);
        const pixels = canvas.getContext("2d").getImageData(0, 0, canvas.width, canvas.height).data;
        const gray = new Uint8Array(canvas.width * canvas.height);

        for (let index = 0; index < gray.length; index++) {
            const red = pixels[index * 4];
            const green = pixels[index * 4 + 1];
            const blue = pixels[index * 4 + 2];
            gray[index] = Math.round(0.299 * red + 0.587 * green + 0.114 * blue);
        }

        return gray;
    }

    /*
     * Where the logo covers the modules of its area: the highest opacity of the logo over each module, 0 to 255,
     * row by row. The logo is placed as in drawLogo, with several samples per module, so a thin part counts as well.
     * C# draws the light border around the logo from it.
     */
    async function logoOpacity(dataUri, modules) {
        const samples = 8;
        const image = await loadImage(dataUri);
        const size = modules * samples;

        const canvas = document.createElement("canvas");
        canvas.width = size;
        canvas.height = size;
        const context = canvas.getContext("2d");

        const imageWidth = image.naturalWidth || 1;
        const imageHeight = image.naturalHeight || 1;
        const scale = Math.min(size / imageWidth, size / imageHeight);
        const width = imageWidth * scale;
        const height = imageHeight * scale;
        context.imageSmoothingEnabled = true;
        context.drawImage(image, (size - width) / 2, (size - height) / 2, width, height);

        const pixels = context.getImageData(0, 0, size, size).data;
        const opacity = new Uint8Array(modules * modules);

        for (let y = 0; y < size; y++) {
            const row = Math.floor(y / samples) * modules;

            for (let x = 0; x < size; x++) {
                const alpha = pixels[(y * size + x) * 4 + 3];
                const index = row + Math.floor(x / samples);

                if (alpha > opacity[index]) {
                    opacity[index] = alpha;
                }
            }
        }

        return opacity;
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

    const logoKey = "qr-generator.logo";

    function loadLogo() {
        try {
            return localStorage.getItem(logoKey);
        } catch {
            return null;
        }
    }

    function saveLogo(dataUri) {
        try {
            localStorage.setItem(logoKey, dataUri);
        } catch {
        }
    }

    function removeLogo() {
        try {
            localStorage.removeItem(logoKey);
        } catch {
        }
    }

    window.qrGenerator = {
        downloadFile, sharePng, copyText, copyPng, pngWithLogo, grayWithLogo, logoOpacity,
        loadSettings, saveSettings, loadLogo, saveLogo, removeLogo,
    };
})();
