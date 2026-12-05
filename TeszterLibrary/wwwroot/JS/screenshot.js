// Képernyőkép a visszajelzéshez: az aktuális lap látható része JPEG data URI-ként (a FeedbackButton használja).
// A DOM-ot rajzoljuk le (modern-screenshot): nem kér engedélyt a böngészőtől, de nem pixelhű. A Fluent UI v5
// web componentjei (shadow DOM) és a modern CSS miatt ezt választottuk a html2canvas helyett. A könyvtár csak
// az első használatkor töltődik be. Ha bármi nem sikerül, null jön vissza: a visszajelzés kép nélkül is elküldhető.

const LibraryUrl = "https://cdn.jsdelivr.net/npm/modern-screenshot@4.7.0/+esm";
// A szerver legfeljebb 2 MB-os képet fogad (Uploads:MaxImageBytes); a base64 ~4/3-szoros, hagyunk tartalékot.
const MaxDataUriLength = 2_500_000;
const TimeoutMs = 10_000;

let library;

async function load() {
    library ??= await import(LibraryUrl);
    return library;
}

function withTimeout(promise, ms) {
    return Promise.race([promise, new Promise((_, reject) => setTimeout(() => reject(new Error("időtúllépés")), ms))]);
}

function backgroundColor() {
    const color = getComputedStyle(document.body).backgroundColor;
    return !color || color === "rgba(0, 0, 0, 0)" || color === "transparent" ? "#ffffff" : color;
}

async function render(lib, scale, quality) {
    const width = window.innerWidth;
    const height = window.innerHeight;
    return await lib.domToJpeg(document.body, {
        width,
        height,
        scale,
        quality,
        backgroundColor: backgroundColor(),
        // A görgetett lapnál a látható rész kerüljön a képre (a klónt toljuk el).
        style: { transform: `translate(${-window.scrollX}px, ${-window.scrollY}px)`, transformOrigin: "top left" },
        // A data-feedback-ignore jelölésű elemek (pl. maga a visszajelzés gomb jelzője) nem kerülnek a képre.
        filter: node => !(node instanceof Element && node.hasAttribute("data-feedback-ignore")),
        fetch: { requestInit: { credentials: "same-origin" } },
        timeout: 3000,
    });
}

/** A látható lap képe JPEG data URI-ként, vagy null, ha nem sikerült. */
export async function capture() {
    try {
        const lib = await withTimeout(load(), TimeoutMs);
        const baseScale = Math.min(1, 1600 / Math.max(1, window.innerWidth));
        for (const [scale, quality] of [[baseScale, 0.75], [baseScale, 0.55], [baseScale * 0.6, 0.6]]) {
            const dataUri = await withTimeout(render(lib, scale, quality), TimeoutMs);
            if (typeof dataUri === "string" && dataUri.startsWith("data:image/jpeg") && dataUri.length <= MaxDataUriLength) {
                return dataUri;
            }
        }
    } catch (e) {
        console.warn("A képernyőkép nem készült el:", e);
    }
    return null;
}

/** A hibakereséshez csatolt böngészőadatok. */
export function clientInfo() {
    return {
        userAgent: navigator.userAgent,
        viewport: `${window.innerWidth}×${window.innerHeight}`,
    };
}
