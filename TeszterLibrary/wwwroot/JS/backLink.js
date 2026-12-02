// „Vissza”: az előző oldalra a böngésző előzményei szerint; ha nincs (közvetlenül megnyitott lap), a megadott címre.
export function goBack(fallback) {
    if (window.history.length > 1) {
        window.history.back();
    } else {
        window.location.assign(fallback);
    }
}
