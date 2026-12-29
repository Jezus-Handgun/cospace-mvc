// Formularz sali: podgląd karty na żywo
(function () {
    'use strict';
    const q = s => document.querySelector(s);
    const bind = (sel, fn) => { const el = q(`[data-preview="${sel}"]`); if (el) { el.addEventListener('input', () => fn(el)); el.addEventListener('change', () => fn(el)); } };

    bind('name', el => q('#pvName').textContent = el.value || 'Nazwa sali');
    bind('location', el => q('#pvLocation').textContent = el.value || 'lokalizacja');
    bind('capacity', el => q('#pvCapacity').textContent = el.value || '0');
    bind('price', el => q('#pvPrice').textContent = CoSpace.money.format(parseFloat(el.value || '0')));
    bind('type', el => q('#pvType').textContent = el.selectedOptions[0]?.textContent ?? '');
    bind('color', el => {
        q('#pvCover').style.setProperty('--room-color', el.value);
        q('#colorText').value = el.value;
    });
})();
