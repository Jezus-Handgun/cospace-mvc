// Formularz rezerwacji: AJAX pobiera wolne godziny sali (GET /api/rooms/{id}/day),
// buduje oś czasu, listy godzin "od/do" i na bieżąco liczy koszt.
(function () {
    'use strict';
    const form = document.getElementById('reservationForm');
    if (!form) return;

    const $ = sel => form.querySelector(sel);
    const roomSel = $('#RoomId'), dateInp = $('#Date'), startSel = $('#StartTime'), endSel = $('#EndTime');
    const attendees = $('#Attendees'), notes = $('#Notes');
    const timeline = document.getElementById('timeline'), scale = document.getElementById('timelineScale');
    const dayInfo = document.getElementById('dayInfo'), chips = document.getElementById('freeChips');
    const exclude = form.dataset.exclude;

    let day = null;
    let initialStart = form.dataset.initialStart || '';
    let initialEnd = form.dataset.initialEnd || '';
    let requestNo = 0;

    const pad = n => String(n).padStart(2, '0');
    const toMin = s => { const [h, m] = s.split(':').map(Number); return h * 60 + m; };
    const toHm = m => `${pad(Math.floor(m / 60))}:${pad(m % 60)}`;
    const hoursText = mins => {
        const h = mins / 60;
        return (Number.isInteger(h) ? h : h.toFixed(1).replace('.', ',')) + ' godz.';
    };

    function selectedRoom() {
        const opt = roomSel.selectedOptions[0];
        if (!opt || !opt.value) return null;
        return {
            name: opt.textContent.split(' (')[0],
            price: parseFloat(opt.dataset.price),
            capacity: parseInt(opt.dataset.capacity, 10),
            color: opt.dataset.color,
            location: opt.dataset.location
        };
    }

    function setOptions(select, items, placeholder) {
        select.innerHTML = '';
        const first = document.createElement('option');
        first.value = '';
        first.textContent = placeholder;
        select.appendChild(first);
        for (const it of items) {
            const o = document.createElement('option');
            o.value = it.value;
            o.textContent = it.label;
            select.appendChild(o);
        }
    }

    async function loadDay() {
        const roomId = roomSel.value, date = dateInp.value;
        day = null;
        updateSummary();
        if (!roomId || !date) {
            dayInfo.textContent = 'Wybierz salę i datę, aby zobaczyć wolne godziny.';
            timeline.innerHTML = ''; scale.innerHTML = ''; chips.innerHTML = '';
            return;
        }
        const myRequest = ++requestNo;
        dayInfo.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Sprawdzam dostępność…';
        try {
            let url = `${form.dataset.api}${roomId}/day?date=${encodeURIComponent(date)}`;
            if (exclude) url += `&excludeReservationId=${exclude}`;
            const data = await CoSpace.api(url);
            if (myRequest !== requestNo) return; // nowsze zapytanie w toku
            day = data;
            renderStarts();
            renderTimeline();
            renderInfo();
        } catch (e) {
            dayInfo.textContent = 'Nie udało się pobrać dostępności: ' + e.message;
        }
    }

    function renderInfo() {
        chips.innerHTML = '';
        if (!day.windows.length) {
            dayInfo.innerHTML = '<i class="bi bi-door-closed me-1"></i>W tym dniu sala nie przyjmuje rezerwacji. Wybierz inny dzień.';
            return;
        }
        const freeMinutes = day.free.reduce((s, f) => s + toMin(f.end) - toMin(f.start), 0);
        const open = day.windows.map(w => `${w.start}–${w.end}`).join(', ');
        dayInfo.innerHTML = `<i class="bi bi-clock me-1"></i>Godziny otwarcia: <strong>${open}</strong> · wolne łącznie: <strong>${hoursText(freeMinutes)}</strong>`;
        if (!day.free.length) {
            dayInfo.innerHTML += '<br><span class="text-danger">Brak wolnych terminów w tym dniu.</span>';
        }
        for (const f of day.free) {
            const b = document.createElement('button');
            b.type = 'button';
            b.className = 'btn btn-sm btn-outline-success';
            b.innerHTML = `<i class="bi bi-check2 me-1"></i>${f.start}–${f.end}`;
            b.title = 'Ustaw początek na ' + f.start;
            b.addEventListener('click', () => chooseStart(toMin(f.start)));
            chips.appendChild(b);
        }
    }

    function renderStarts() {
        const prev = startSel.value || initialStart;
        const items = [];
        for (const f of day.free) {
            for (let t = toMin(f.start); t + day.minMinutes <= toMin(f.end); t += day.slotMinutes) {
                items.push({ value: toHm(t), label: toHm(t) });
            }
        }
        setOptions(startSel, items, items.length ? '-- wybierz --' : 'brak wolnych godzin');
        if (items.some(i => i.value === prev)) startSel.value = prev;
        initialStart = '';
        renderEnds();
    }

    function freeIntervalFor(startMin) {
        return day?.free.find(f => toMin(f.start) <= startMin && startMin < toMin(f.end));
    }

    function renderEnds() {
        const prev = endSel.value || initialEnd;
        initialEnd = '';
        if (!day || !startSel.value) {
            setOptions(endSel, [], '-- najpierw wybierz początek --');
            updateSummary();
            return;
        }
        const s = toMin(startSel.value);
        const f = freeIntervalFor(s);
        const items = [];
        if (f) {
            const max = Math.min(toMin(f.end), s + day.maxHours * 60);
            for (let t = s + day.minMinutes; t <= max; t += day.slotMinutes) {
                items.push({ value: toHm(t), label: `${toHm(t)}  (${hoursText(t - s)})` });
            }
        }
        setOptions(endSel, items, '-- wybierz --');
        if (items.some(i => i.value === prev)) endSel.value = prev;
        else if (items.length) endSel.value = items[Math.min(1, items.length - 1)].value; // domyślnie 1 godzina
        updateSummary();
    }

    function chooseStart(minutes) {
        const value = toHm(minutes);
        if ([...startSel.options].some(o => o.value === value)) {
            startSel.value = value;
            endSel.value = '';
            renderEnds();
            renderTimeline();
            $(`[data-valmsg-for="StartTime"]`)?.replaceChildren();
        }
    }

    function renderTimeline() {
        timeline.innerHTML = ''; scale.innerHTML = '';
        if (!day) return;
        let from = 7 * 60, to = 21 * 60;
        if (day.windows.length) {
            from = Math.min(...day.windows.map(w => toMin(w.start)));
            to = Math.max(...day.windows.map(w => toMin(w.end)));
        }
        from = Math.floor(from / 60) * 60; to = Math.ceil(to / 60) * 60;
        const span = to - from;
        const pos = m => ((m - from) / span * 100) + '%';
        const seg = (cls, a, b, title) => {
            const d = document.createElement('div');
            d.className = 'seg ' + cls;
            d.style.left = pos(a);
            d.style.width = ((b - a) / span * 100) + '%';
            if (title) d.title = title;
            timeline.appendChild(d);
            return d;
        };
        for (const f of day.free) {
            const a = toMin(f.start), b = toMin(f.end);
            const d = seg('free', a, b, `Wolne ${f.start}–${f.end} (kliknij, aby wybrać)`);
            d.addEventListener('click', e => {
                const rect = d.getBoundingClientRect();
                const ratio = (e.clientX - rect.left) / rect.width;
                let m = a + Math.floor(ratio * (b - a) / day.slotMinutes) * day.slotMinutes;
                m = Math.min(m, b - day.minMinutes);
                chooseStart(m);
            });
        }
        for (const b of day.busy) seg('busy', toMin(b.start), toMin(b.end), `Zajęte ${b.start}–${b.end}`);
        if (startSel.value && endSel.value) seg('selected', toMin(startSel.value), toMin(endSel.value), 'Twój wybór');

        for (let h = from; h <= to; h += (span > 10 * 60 ? 120 : 60)) {
            const s = document.createElement('span');
            s.style.left = pos(h);
            s.textContent = toHm(h);
            scale.appendChild(s);
        }
    }

    function updateSummary() {
        const room = selectedRoom();
        const set = (id, v) => { document.getElementById(id).textContent = v; };
        if (room) {
            set('sumRoom', room.name);
            set('sumLocation', room.location);
            set('sumPrice', CoSpace.money.format(room.price));
            document.getElementById('sumColor').style.background = room.color;
            attendees.max = room.capacity;
            const hint = document.getElementById('capacityHint');
            const over = parseInt(attendees.value || '0', 10) > room.capacity;
            hint.textContent = over ? `Ta sala mieści maksymalnie ${room.capacity} os.` : `Maksymalnie ${room.capacity} os.`;
            hint.classList.toggle('text-danger', over);
            attendees.classList.toggle('is-invalid', over);
        }
        if (dateInp.value) {
            const d = new Date(dateInp.value + 'T12:00:00');
            set('sumDate', d.toLocaleDateString('pl-PL', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' }));
        } else set('sumDate', '–');

        if (startSel.value && endSel.value) {
            const mins = toMin(endSel.value) - toMin(startSel.value);
            set('sumTime', `${startSel.value}–${endSel.value}`);
            set('sumHours', hoursText(mins));
            set('sumTotal', CoSpace.money.format(room ? room.price * mins / 60 : 0));
        } else {
            set('sumTime', '–'); set('sumHours', '–'); set('sumTotal', CoSpace.money.format(0));
        }
    }

    roomSel.addEventListener('change', loadDay);
    dateInp.addEventListener('change', loadDay);
    startSel.addEventListener('change', () => { renderEnds(); renderTimeline(); });
    endSel.addEventListener('change', () => { updateSummary(); renderTimeline(); });
    attendees.addEventListener('input', updateSummary);
    if (notes) {
        const counter = document.getElementById('notesCount');
        const upd = () => { counter.textContent = notes.value.length; };
        notes.addEventListener('input', upd);
        upd();
    }

    // Dodatkowa walidacja przed wysłaniem (poza jQuery Validation)
    form.addEventListener('submit', e => {
        const room = selectedRoom();
        if (room && parseInt(attendees.value || '0', 10) > room.capacity) {
            e.preventDefault();
            attendees.focus();
            CoSpace.toast(`Ta sala mieści maksymalnie ${room.capacity} os.`, 'warning');
        }
    });

    loadDay();
})();
