// Kalendarz dostępności sali (FullCalendar) – zaznaczenie przedziału przenosi do formularza rezerwacji
(function () {
    'use strict';
    const el = document.getElementById('roomCalendar');
    if (!el) return;

    const pad = n => String(n).padStart(2, '0');
    const ymd = d => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`;
    const hm = (d, base) => (ymd(d) !== ymd(base)) ? '24:00' : `${pad(d.getHours())}:${pad(d.getMinutes())}`;

    const calendar = new FullCalendar.Calendar(el, {
        locale: 'pl',
        initialView: window.innerWidth < 768 ? 'timeGridDay' : 'timeGridWeek',
        initialDate: el.dataset.initial,
        firstDay: 1,
        height: 'auto',
        slotMinTime: '07:00:00',
        slotMaxTime: '21:00:00',
        slotDuration: '00:30:00',
        allDaySlot: false,
        nowIndicator: true,
        headerToolbar: { left: 'prev,next today', center: 'title', right: 'timeGridWeek,timeGridDay' },
        events: el.dataset.events,
        selectable: el.dataset.selectable === 'true',
        selectMirror: true,
        selectOverlap: ev => ev.display === 'background',
        selectAllow: info => info.start >= new Date() && ymd(info.start) === ymd(new Date(info.end.getTime() - 1)),
        select: info => {
            const url = new URL(el.dataset.create, window.location.origin);
            url.searchParams.set('date', ymd(info.start));
            url.searchParams.set('start', hm(info.start, info.start));
            url.searchParams.set('end', hm(info.end, info.start));
            window.location.href = url.toString();
        }
    });
    calendar.render();
})();
