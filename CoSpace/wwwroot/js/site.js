// CoSpace – wspólne funkcje JavaScript
(function () {
    'use strict';

    const csrfToken = () => document.querySelector('meta[name="csrf-token"]')?.content ?? '';

    /**
     * Wywołanie API przez fetch(): dodaje nagłówek z tokenem antyforgery i parsuje JSON.
     * Rzuca błąd z komunikatem z serwera, gdy odpowiedź nie jest OK.
     */
    async function api(url, options = {}) {
        const opts = {
            method: options.method ?? 'GET',
            headers: {
                'Accept': 'application/json',
                'RequestVerificationToken': csrfToken(),
                ...(options.body !== undefined ? { 'Content-Type': 'application/json' } : {})
            },
            credentials: 'same-origin',
            body: options.body !== undefined ? JSON.stringify(options.body) : undefined
        };
        const response = await fetch(url, opts);
        let data = null;
        const text = await response.text();
        if (text) {
            try { data = JSON.parse(text); } catch { data = { message: text }; }
        }
        if (!response.ok) {
            const message = data?.message ?? data?.title ?? data?.error ?? `Błąd ${response.status}`;
            const err = new Error(message);
            err.status = response.status;
            throw err;
        }
        return data;
    }

    /** Powiadomienie typu "toast" (Bootstrap). type: success | danger | warning | info */
    function toast(message, type = 'success') {
        let container = document.getElementById('toastContainer');
        if (!container) return alert(message);
        const icons = { success: 'bi-check-circle-fill', danger: 'bi-exclamation-octagon-fill', warning: 'bi-exclamation-triangle-fill', info: 'bi-info-circle-fill' };
        const el = document.createElement('div');
        el.className = `toast align-items-center text-bg-${type}`;
        el.setAttribute('role', 'status');
        el.innerHTML = `<div class="d-flex"><div class="toast-body"><i class="bi ${icons[type] ?? icons.info} me-2"></i></div>
            <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Zamknij"></button></div>`;
        el.querySelector('.toast-body').append(document.createTextNode(message));
        container.appendChild(el);
        const t = new bootstrap.Toast(el, { delay: 4500 });
        el.addEventListener('hidden.bs.toast', () => el.remove());
        t.show();
    }

    const money = new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'PLN' });

    function escapeHtml(value) {
        return String(value ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    }

    window.CoSpace = { api, toast, money, escapeHtml };

    document.addEventListener('DOMContentLoaded', () => {
        // Podpowiedzi (tooltipy)
        document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(el => new bootstrap.Tooltip(el));

        // Komunikaty TempData pokazujemy jako toasty
        document.querySelectorAll('[data-toast]').forEach(el => toast(el.dataset.toast, el.dataset.type || 'success'));

        // Uniwersalne okno potwierdzenia: <button data-confirm="Treść" data-confirm-action="/url" data-confirm-title="...">
        const modalEl = document.getElementById('confirmModal');
        if (modalEl) {
            const modal = new bootstrap.Modal(modalEl);
            document.addEventListener('click', e => {
                const btn = e.target.closest('[data-confirm-action]');
                if (!btn) return;
                e.preventDefault();
                modalEl.querySelector('.modal-title').textContent = btn.dataset.confirmTitle || 'Potwierdź operację';
                modalEl.querySelector('.confirm-text').textContent = btn.dataset.confirm || 'Czy na pewno?';
                const form = modalEl.querySelector('form');
                form.action = btn.dataset.confirmAction;
                const submit = form.querySelector('button[type="submit"]');
                submit.className = 'btn ' + (btn.dataset.confirmClass || 'btn-danger');
                submit.textContent = btn.dataset.confirmButton || 'Potwierdź';
                const commentWrap = modalEl.querySelector('.confirm-comment');
                commentWrap.classList.toggle('d-none', btn.dataset.confirmComment === undefined);
                commentWrap.querySelector('textarea').value = '';
                const idInput = form.querySelector('input[name="Id"]');
                idInput.value = btn.dataset.confirmId || '';
                idInput.disabled = !btn.dataset.confirmId; // pusty Id nie może nadpisać id z adresu
                form.querySelector('input[name="returnUrl"]').value = btn.dataset.confirmReturn || '';
                modal.show();
            });
        }

        // Formularze filtrów: automatyczne wysłanie po zmianie pola (pole wyszukiwania – po Enter lub opuszczeniu)
        document.querySelectorAll('form[data-autosubmit]').forEach(form => {
            form.addEventListener('change', () => form.requestSubmit());
        });
    });
})();
