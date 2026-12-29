// Logowanie / rejestracja: pokazywanie hasła, wskaźnik siły hasła, konta demo
(function () {
    'use strict';

    document.querySelectorAll('[data-toggle-password]').forEach(btn => {
        btn.addEventListener('click', () => {
            const input = document.querySelector(btn.dataset.togglePassword);
            const show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            btn.querySelector('i').className = show ? 'bi bi-eye-slash' : 'bi bi-eye';
        });
    });

    document.querySelectorAll('[data-fill-login]').forEach(btn => {
        btn.addEventListener('click', () => {
            const [email, password] = btn.dataset.fillLogin.split('|');
            document.getElementById('Email').value = email;
            document.getElementById('Password').value = password;
        });
    });

    const pw = document.querySelector('#registerForm #Password');
    if (pw) {
        const rules = {
            len: v => v.length >= 8,
            upper: v => /[A-ZĄĆĘŁŃÓŚŹŻ]/.test(v),
            lower: v => /[a-ząćęłńóśźż]/.test(v),
            digit: v => /\d/.test(v)
        };
        const bar = document.getElementById('pwStrength');
        pw.addEventListener('input', () => {
            let ok = 0;
            for (const [name, test] of Object.entries(rules)) {
                const passed = test(pw.value);
                if (passed) ok++;
                const li = document.querySelector(`#pwRules [data-rule="${name}"]`);
                li.classList.toggle('text-success', passed);
                li.querySelector('i').className = (passed ? 'bi bi-check-circle-fill' : 'bi bi-circle') + ' me-1';
            }
            const bonus = /[^A-Za-z0-9]/.test(pw.value) && pw.value.length >= 12 ? 1 : 0;
            const score = Math.min(100, (ok + bonus) * 22);
            bar.style.width = score + '%';
            bar.className = 'progress-bar ' + (score < 50 ? 'bg-danger' : score < 88 ? 'bg-warning' : 'bg-success');
        });

        // Regulamin: walidacja po stronie klienta (pole typu checkbox)
        const form = document.getElementById('registerForm');
        form.addEventListener('submit', e => {
            const terms = document.getElementById('AcceptTerms');
            const err = document.getElementById('termsError');
            if (!terms.checked) {
                e.preventDefault();
                err.textContent = 'Musisz zaakceptować regulamin.';
                err.className = 'field-validation-error';
            } else {
                err.textContent = '';
            }
        });
    }
})();
