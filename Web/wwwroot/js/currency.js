/* ══════════════════════════════════════════════
   Currency Widget — fetches rates from /api/currency/rates
   Caches in localStorage for 25 min to avoid repeated requests
══════════════════════════════════════════════ */
(function () {
    'use strict';

    const CACHE_KEY = 'qg_currency';
    const CACHE_TTL = 25 * 60 * 1000; // 25 minutes

    const FLAGS = {
        USD: '🇺🇸', EUR: '🇪🇺', MDL: '🇲🇩',
        UAH: '🇺🇦', RUB: '🇷🇺', RUP: '🏦'
    };

    let rates      = [];
    let activeCode = localStorage.getItem('qg_currency_code') || 'USD';

    const widget   = document.getElementById('currency-widget');
    const toggle   = document.getElementById('currency-toggle');
    const dropdown = document.getElementById('currency-dropdown');
    const listEl   = document.getElementById('currency-list');
    const flagEl   = document.getElementById('cw-flag');
    const codeEl   = document.getElementById('cw-code');
    const rateEl   = document.getElementById('cw-rate');
    const dateEl   = document.getElementById('cw-date');

    if (!widget) return;

    /* ── Toggle dropdown ── */
    toggle.addEventListener('click', function (e) {
        e.stopPropagation();
        widget.classList.toggle('open');
    });

    document.addEventListener('click', function (e) {
        if (!widget.contains(e.target)) widget.classList.remove('open');
    });

    /* ── Load rates ── */
    function loadRates() {
        // Try localStorage cache first
        try {
            const raw = localStorage.getItem(CACHE_KEY);
            if (raw) {
                const cached = JSON.parse(raw);
                if (Date.now() - cached.ts < CACHE_TTL) {
                    applyData(cached.data);
                    return;
                }
            }
        } catch (_) { }

        fetch('/api/currency/rates')
            .then(function (r) { return r.json(); })
            .then(function (data) {
                if (data.error) {
                    showError(data.error);
                    return;
                }
                // Save to cache
                try {
                    localStorage.setItem(CACHE_KEY, JSON.stringify({ ts: Date.now(), data: data }));
                } catch (_) { }
                applyData(data);
            })
            .catch(function (err) {
                showError('Ошибка загрузки');
                console.warn('[currency] fetch failed', err);
            });
    }

    /* ── Render everything ── */
    function applyData(data) {
        rates = data.rates || [];
        if (dateEl) dateEl.textContent = data.date || '';

        renderList();
        updateButton();
    }

    function renderList() {
        if (!listEl) return;

        var html = '<div class="currency-row-labels">' +
            '<span></span><span></span>' +
            '<span class="cr-buy-lbl">Покупка</span>' +
            '<span class="cr-sell-lbl">Продажа</span>' +
            '</div>';

        rates.forEach(function (r) {
            var flag = FLAGS[r.code] || '🏳';
            var active = r.code === activeCode ? ' active' : '';
            html += '<div class="currency-row' + active + '" data-code="' + r.code + '">' +
                '<span class="cr-flag">' + flag + '</span>' +
                '<div class="cr-info">' +
                    '<span class="cr-code">' + r.code + '</span>' +
                    '<span class="cr-name">' + escHtml(r.name) + '</span>' +
                '</div>' +
                '<span class="cr-buy">'  + r.buy  + '</span>' +
                '<span class="cr-sell">' + r.sell + '</span>' +
            '</div>';
        });

        listEl.innerHTML = html;

        // Row click → switch active currency
        listEl.querySelectorAll('.currency-row').forEach(function (row) {
            row.addEventListener('click', function () {
                activeCode = row.dataset.code;
                localStorage.setItem('qg_currency_code', activeCode);
                listEl.querySelectorAll('.currency-row').forEach(function (r) {
                    r.classList.toggle('active', r.dataset.code === activeCode);
                });
                updateButton();
                widget.classList.remove('open');
            });
        });
    }

    function updateButton() {
        var found = rates.find(function (r) { return r.code === activeCode; });
        if (!found && rates.length > 0) {
            found = rates[0];
            activeCode = found.code;
        }
        if (!found) return;

        if (flagEl) flagEl.textContent = FLAGS[found.code] || '🏳';
        if (codeEl) codeEl.textContent = found.code;
        if (rateEl) rateEl.textContent = found.buy; // show buy rate in button
    }

    function showError(msg) {
        if (listEl) listEl.innerHTML = '<div class="currency-loading">' + escHtml(msg) + '</div>';
    }

    function escHtml(s) {
        return String(s)
            .replace(/&/g, '&amp;').replace(/</g, '&lt;')
            .replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }

    /* ── Init ── */
    loadRates();
})();
