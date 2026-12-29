// Kolejka zatwierdzeń – moduł SPA. Dane: GET /api/admin/reservations, decyzje: POST .../approve | .../reject
(function () {
    'use strict';
    const app = document.getElementById('queueApp');
    if (!app) return;

    const api = app.dataset.api;
    const list = document.getElementById('queueList');
    const search = document.getElementById('queueSearch');
    const sort = document.getElementById('queueSort');
    const meta = document.getElementById('queueMeta');
    const modalEl = document.getElementById('decisionModal');
    const modal = new bootstrap.Modal(modalEl);
    const esc = CoSpace.escapeHtml;

    const state = { status: 'Pending', items: [], pending: null, loading: false };

    const statusClass = { Pending: 'status-pending', Approved: 'status-approved', Rejected: 'status-rejected', Cancelled: 'status-cancelled' };
    const statusIcon = { Pending: 'bi-hourglass-split', Approved: 'bi-check-circle-fill', Rejected: 'bi-x-circle-fill', Cancelled: 'bi-slash-circle' };

    async function load(showSpinner = true) {
        if (state.loading) return;
        state.loading = true;
        if (showSpinner) list.innerHTML = '<div class="card empty-state"><span class="spinner-border text-primary mx-auto mb-2"></span>Ładowanie…</div>';
        try {
            state.items = await CoSpace.api(`${api}?status=${state.status}&upcoming=${state.status === 'Pending' || state.status === 'Approved'}`);
            render();
            meta.textContent = 'Zaktualizowano ' + new Date().toLocaleTimeString('pl-PL');
            refreshCounts();
        } catch (e) {
            list.innerHTML = `<div class="alert alert-danger">Nie udało się pobrać danych: ${esc(e.message)}</div>`;
        } finally {
            state.loading = false;
        }
    }

    async function refreshCounts() {
        try {
            const [pending, approved] = await Promise.all([
                state.status === 'Pending' ? Promise.resolve(state.items) : CoSpace.api(`${api}?status=Pending`),
                state.status === 'Approved' ? Promise.resolve(state.items) : CoSpace.api(`${api}?status=Approved`)
            ]);
            app.querySelector('[data-count="Pending"]').textContent = pending.length;
            app.querySelector('[data-count="Approved"]').textContent = approved.length;
            const badge = document.getElementById('pendingBadge');
            if (badge) { badge.textContent = pending.length; badge.classList.toggle('d-none', pending.length === 0); }
        } catch { /* liczniki są pomocnicze */ }
    }

    function filtered() {
        const q = search.value.trim().toLowerCase();
        let items = state.items.filter(r => !q ||
            [r.roomName, r.userName, r.userEmail, r.title, r.company].some(v => (v || '').toLowerCase().includes(q)));
        const by = sort.value;
        items = [...items].sort((a, b) =>
            by === 'created' ? b.id - a.id :
            by === 'price' ? parseFloat(b.priceText.replace(/[^\d,]/g, '').replace(',', '.')) - parseFloat(a.priceText.replace(/[^\d,]/g, '').replace(',', '.')) :
            new Date(a.start) - new Date(b.start));
        return items;
    }

    function render() {
        const items = filtered();
        if (!items.length) {
            list.innerHTML = `<div class="card empty-state"><i class="bi bi-inbox"></i>
                ${state.status === 'Pending' ? 'Wszystko zrobione – brak rezerwacji do zatwierdzenia 🎉' : 'Brak rezerwacji w tej kategorii.'}</div>`;
            return;
        }
        list.innerHTML = items.map(card).join('');
    }

    function card(r) {
        const canDecide = r.status === 'Pending';
        return `
        <div class="card queue-item reservation-card" style="--room-color:${esc(r.roomColor)}" data-id="${r.id}">
            <div class="card-body">
                <div class="d-flex flex-wrap gap-3 align-items-start">
                    <div class="flex-grow-1" style="min-width:260px">
                        <div class="d-flex align-items-center gap-2 flex-wrap mb-1">
                            <span class="text-muted">#${r.id}</span>
                            <a class="fw-bold text-dark fs-5" href="${app.dataset.details}/${r.id}">${esc(r.title)}</a>
                            <span class="status-badge ${statusClass[r.status]}"><i class="bi ${statusIcon[r.status]}"></i>${esc(r.statusText)}</span>
                        </div>
                        <div class="text-muted">
                            <i class="bi bi-door-open me-1"></i>${esc(r.roomName)}
                            <span class="mx-1">·</span><i class="bi bi-clock me-1"></i>${esc(r.termText)} (${esc(r.hoursText)})
                            <span class="mx-1">·</span><i class="bi bi-people me-1"></i>${r.attendees}/${r.roomCapacity} os.
                        </div>
                        <div class="mt-2"><i class="bi bi-person me-1 text-primary"></i><strong>${esc(r.userName)}</strong>
                            <span class="text-muted">${esc(r.userEmail)}${r.company ? ' · ' + esc(r.company) : ''}</span></div>
                        ${r.notes ? `<div class="small mt-1"><i class="bi bi-chat-left-quote me-1 text-primary"></i>${esc(r.notes)}</div>` : ''}
                        ${r.adminComment ? `<div class="small mt-1 text-muted"><i class="bi bi-chat-left-text me-1"></i>Komentarz: ${esc(r.adminComment)}</div>` : ''}
                        ${r.hasConflict ? `<div class="conflict mt-2"><i class="bi bi-exclamation-triangle me-1"></i>Konflikt: w tym czasie sala ma już zatwierdzoną rezerwację.</div>` : ''}
                    </div>
                    <div class="text-end">
                        <div class="price">${esc(r.priceText)}</div>
                        <div class="small text-muted mb-2">zgłoszono ${esc(r.createdText)}</div>
                        ${canDecide ? `
                        <div class="d-flex gap-2 justify-content-end">
                            <button class="btn btn-success btn-sm" data-action="approve" data-id="${r.id}" ${r.hasConflict ? 'disabled' : ''}><i class="bi bi-check-lg me-1"></i>Zatwierdź</button>
                            <button class="btn btn-outline-danger btn-sm" data-action="reject" data-id="${r.id}"><i class="bi bi-x-lg me-1"></i>Odrzuć</button>
                        </div>` : ''}
                    </div>
                </div>
            </div>
        </div>`;
    }

    // Otwarcie okna decyzji
    list.addEventListener('click', e => {
        const btn = e.target.closest('[data-action]');
        if (!btn) return;
        const r = state.items.find(x => x.id === Number(btn.dataset.id));
        if (!r) return;
        state.pending = { id: r.id, action: btn.dataset.action };
        const approve = btn.dataset.action === 'approve';
        document.getElementById('decisionTitle').textContent = approve ? `Zatwierdzić rezerwację #${r.id}?` : `Odrzucić rezerwację #${r.id}?`;
        document.getElementById('decisionText').textContent = `${r.roomName}, ${r.termText} – ${r.userName}`;
        const submit = document.getElementById('decisionSubmit');
        submit.className = 'btn ' + (approve ? 'btn-success' : 'btn-danger');
        submit.textContent = approve ? 'Zatwierdź' : 'Odrzuć';
        document.getElementById('decisionComment').value = '';
        document.getElementById('decisionCount').textContent = '0';
        modal.show();
    });

    document.getElementById('decisionComment').addEventListener('input', e => {
        document.getElementById('decisionCount').textContent = e.target.value.length;
    });

    // Wysłanie decyzji przez API
    document.getElementById('decisionForm').addEventListener('submit', async e => {
        e.preventDefault();
        if (!state.pending) return;
        const { id, action } = state.pending;
        const submit = document.getElementById('decisionSubmit');
        submit.disabled = true;
        try {
            const res = await CoSpace.api(`${api}/${id}/${action}`, {
                method: 'POST',
                body: { comment: document.getElementById('decisionComment').value }
            });
            modal.hide();
            CoSpace.toast(res.message, action === 'approve' ? 'success' : 'warning');
            const el = list.querySelector(`[data-id="${id}"].queue-item`);
            if (el) el.classList.add('leaving');
            setTimeout(() => {
                state.items = state.items.filter(x => x.id !== id);
                render();
                refreshCounts();
            }, 250);
        } catch (err) {
            CoSpace.toast(err.message, 'danger');
            if (err.status === 409 || err.status === 400) load(false);
        } finally {
            submit.disabled = false;
            state.pending = null;
        }
    });

    // Zakładki statusów
    document.getElementById('statusTabs').addEventListener('click', e => {
        const btn = e.target.closest('[data-status]');
        if (!btn) return;
        app.querySelectorAll('#statusTabs .nav-link').forEach(b => b.classList.toggle('active', b === btn));
        state.status = btn.dataset.status;
        load();
    });

    search.addEventListener('input', render);
    sort.addEventListener('change', render);
    document.getElementById('refreshBtn').addEventListener('click', () => load());
    setInterval(() => { if (!document.hidden && !modalEl.classList.contains('show')) load(false); }, 30000);

    load();
})();
