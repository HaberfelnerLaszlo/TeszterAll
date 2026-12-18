// Görgethető lista: a megadott azonosítójú elemet a végére görgeti (a legutóbbi elemek látszanak).
export function scrollToEnd(id) {
    const el = document.getElementById(id);
    if (el) el.scrollTop = el.scrollHeight;
}
