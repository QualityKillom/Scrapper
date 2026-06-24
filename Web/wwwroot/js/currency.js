/* ══════════════════════════════════════════════
   Currency Widget — fetches rates from /api/currency/rates
   Caches in localStorage for 25 min to avoid repeated requests
   Publishes window event 'qg:currency-change' on selection change
══════════════════════════════════════════════ */
(function () {
    'use strict';

    const CACHE_KEY      = 'qg_currency';
    const CACHE_TTL      = 25 * 60 * 1000; // 25 minutes
    const CODE_KEY       = 'qg_currency_code';
    const RATES_KEY      = 'qg_currency_rates'; // full rates array stored here
    const RATE_KEY       = 'qg_currency_rate';  // 1 MDL → N selected (or 1 if MDL)
    const SYMBOL_KEY     = 'qg_currency_symbol';

    const FLAGS = {
        USD: '🇺🇸', EUR: '🇪🇺', MDL: '🇲🇩', RON: '🇲🇩',
        UAH: '🇺🇦', RUB: '🇷🇺', RUP: '🏦', GBP: '🇬🇧',
        CHF: '🇨🇭', CNY: '🇨🇳', PLN: '🇵🇱', CZK: '🇨🇿'
    };

    let rates      = [];
    let activeCode = localStorage.getItem(CODE_KEY) || 'MDL';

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
                if (data.error) { showError(data.error); return; }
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

        // Store full rates array for other pages
        try { localStorage.setItem(RATES_KEY, JSON.stringify(rates)); } catch (_) { }

        renderList();
        updateButton();
        publishRate(activeCode);
    }

    /* ── Compute & publish 1 MDL → activeCode rate ── */
    function computeRate(code) {
        if (!code || code === 'MDL') return 1;

        // Find MDL entry in rates (MDL/RUP pair)
        const mdlEntry = rates.find(function (r) { return r.code === 'MDL' || r.code === 'RON'; });
        const selEntry = rates.find(function (r) { return r.code === code; });

        if (!mdlEntry || !selEntry) return null; // can't convert

        const mdlBuy = parseFloat((mdlEntry.buy  || '0').replace(',', '.'));
        const selBuy = parseFloat((selEntry.buy   || '0').replace(',', '.'));

        if (selBuy <= 0 || mdlBuy <= 0) return null;
        return mdlBuy / selBuy; // 1 MDL = x [selected]
    }

    function publishRate(code) {
        const rate = computeRate(code);
        const effectiveRate = (rate !== null) ? rate : 1;
        let effectiveCode = (rate !== null) ? code : 'MDL';

        // Базовая валюта каталога — приднестровский рубль (RUP).
        // Флаг 🇲🇩 и пункт MDL остаются в виджете для конвертации,
        // но цены без конвертации подписываются как RUP.
        const label = (effectiveCode === 'MDL') ? 'RUP' : effectiveCode;

        try {
            localStorage.setItem(RATE_KEY,   String(effectiveRate));
            localStorage.setItem(SYMBOL_KEY, label);
        } catch (_) { }

        window.dispatchEvent(new CustomEvent('qg:currency-change', {
            detail: { code: label, rate: effectiveRate }
        }));
    }

    function renderList() {
        if (!listEl) return;

        var html = '<div class="currency-row-labels">' +
            '<span></span><span></span>' +
            '<span class="cr-buy-lbl">Покупка</span>' +
            '<span class="cr-sell-lbl">Продажа</span>' +
            '</div>';

        // Add MDL as a special "native" option at the top
        html += '<div class="currency-row' + (activeCode === 'MDL' ? ' active' : '') + '" data-code="MDL">' +
            '<span class="cr-flag">🇲🇩</span>' +
            '<div class="cr-info"><span class="cr-code">MDL</span><span class="cr-name">Молдавский лей</span></div>' +
            '<span class="cr-buy">—</span><span class="cr-sell">—</span>' +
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
                localStorage.setItem(CODE_KEY, activeCode);
                listEl.querySelectorAll('.currency-row').forEach(function (r) {
                    r.classList.toggle('active', r.dataset.code === activeCode);
                });
                updateButton();
                publishRate(activeCode);
                widget.classList.remove('open');
            });
        });
    }

    function updateButton() {
        if (activeCode === 'MDL') {
            if (flagEl) flagEl.textContent = '🇲🇩';
            if (codeEl) codeEl.textContent = 'MDL';
            if (rateEl) rateEl.textContent = '';
            return;
        }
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
