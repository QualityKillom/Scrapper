(function () {
  'use strict';

  // ═══════════════════════════════════════════════════════════
  //  HELPERS
  // ═══════════════════════════════════════════════════════════
  function hexToRgb(hex) {
    var m = hex.match(/^#([a-f\d]{2})([a-f\d]{2})([a-f\d]{2})$/i);
    return m
      ? parseInt(m[1], 16) + ',' + parseInt(m[2], 16) + ',' + parseInt(m[3], 16)
      : '0,245,160';
  }
  function shade(hex, p) {
    var n = parseInt(hex.slice(1), 16), t = p < 0 ? 0 : 255, P = p < 0 ? -p : p;
    var R = n >> 16, G = (n >> 8) & 0xff, B = n & 0xff;
    R = Math.round((t - R) * P / 100) + R;
    G = Math.round((t - G) * P / 100) + G;
    B = Math.round((t - B) * P / 100) + B;
    return '#' + (0x1000000 + R * 0x10000 + G * 0x100 + B).toString(16).slice(1);
  }
  function getToken() {
    var el = document.querySelector('input[name="__RequestVerificationToken"]');
    return el ? el.value : '';
  }

  var DEFAULT_ACCENT = '#00f5a0';
  var THEME_KEY  = 'qg-theme';
  var ACCENT_KEY = 'qg-accent';

  // ═══════════════════════════════════════════════════════════
  //  APPLY THEME
  // ═══════════════════════════════════════════════════════════
  function applyTheme(theme) {
    document.documentElement.dataset.theme = theme;
    localStorage.setItem(THEME_KEY, theme);
    document.querySelectorAll('.tc-theme-opt').forEach(function (b) {
      b.classList.toggle('is-active', b.dataset.theme === theme);
    });
  }

  // ═══════════════════════════════════════════════════════════
  //  APPLY ACCENT COLOR
  // ═══════════════════════════════════════════════════════════
  function applyAccent(hex) {
    if (!hex || !/^#[0-9a-f]{6}$/i.test(hex)) return;
    var rgb = hexToRgb(hex);
    var s   = document.documentElement.style;
    s.setProperty('--accent',          hex);
    s.setProperty('--accent-2',        shade(hex, 10));
    s.setProperty('--accent-hover',    shade(hex, -12));
    s.setProperty('--accent-rgb',      rgb);
    s.setProperty('--accent-gradient', 'linear-gradient(135deg,' + hex + ',' + shade(hex, 10) + ')');
    s.setProperty('--border',          'rgba(' + rgb + ',0.15)');
    s.setProperty('--shadow-hover',    '0 8px 40px rgba(' + rgb + ',0.15)');
    s.setProperty('--shadow-glow',     '0 0 30px rgba(' + rgb + ',0.25)');
    localStorage.setItem(ACCENT_KEY, hex);

    // dot in dropdown
    var dot = document.getElementById('currentAccentPreview');
    if (dot) { dot.style.background = hex; dot.style.boxShadow = '0 0 0 2px rgba(' + rgb + ',0.35)'; }

    // hex label in customizer
    var hexEl = document.getElementById('tcColorHex');
    if (hexEl) hexEl.textContent = hex;

    // color picker value
    var picker = document.getElementById('tcColorPicker');
    if (picker) picker.value = hex;

    // active preset swatch
    document.querySelectorAll('.tc-preset').forEach(function (sw) {
      sw.classList.toggle('is-active', sw.dataset.color === hex);
    });
  }

  // ── Restore saved preferences ────────────────────────────────
  applyTheme(localStorage.getItem(THEME_KEY) || 'dark');
  applyAccent(localStorage.getItem(ACCENT_KEY) || DEFAULT_ACCENT);

  // ═══════════════════════════════════════════════════════════
  //  SCROLL EFFECT
  // ═══════════════════════════════════════════════════════════
  var header = document.querySelector('.header');
  if (header) {
    window.addEventListener('scroll', function () {
      header.classList.toggle('scrolled', window.scrollY > 10);
    }, { passive: true });
  }

  // ═══════════════════════════════════════════════════════════
  //  ACCOUNT DROPDOWN
  // ═══════════════════════════════════════════════════════════
  var accountToggle   = document.querySelector('.account-toggle');
  var accountDropdown = document.querySelector('.account-dropdown');
  if (accountToggle && accountDropdown) {
    accountToggle.addEventListener('click', function (e) {
      e.stopPropagation();
      accountDropdown.classList.toggle('open');
    });
    document.addEventListener('click', function () {
      accountDropdown.classList.remove('open');
    });
    accountDropdown.addEventListener('click', function (e) { e.stopPropagation(); });
  }

  // ═══════════════════════════════════════════════════════════
  //  LOGOUT MODAL
  // ═══════════════════════════════════════════════════════════
  var logoutModal      = document.getElementById('logoutModal');
  var logoutForm       = document.getElementById('logout-form');
  var logoutOpenBtn    = document.getElementById('openLogoutConfirm');
  var logoutConfirmBtn = document.getElementById('logoutConfirm');
  var logoutCancelBtn  = document.getElementById('logoutCancel');
  var lgX = logoutModal ? logoutModal.querySelector('.lg-modal__x') : null;
  var lgBackdrop = logoutModal ? logoutModal.querySelector('.lg-modal__backdrop') : null;

  function openLogoutModal() {
    if (logoutModal) logoutModal.classList.add('is-open');
    if (accountDropdown) accountDropdown.classList.remove('open');
  }
  function closeLogoutModal() {
    if (logoutModal) logoutModal.classList.remove('is-open');
  }

  if (logoutOpenBtn)   logoutOpenBtn.addEventListener('click', openLogoutModal);
  if (logoutCancelBtn) logoutCancelBtn.addEventListener('click', closeLogoutModal);
  if (lgX)             lgX.addEventListener('click', closeLogoutModal);
  if (lgBackdrop)      lgBackdrop.addEventListener('click', closeLogoutModal);

  if (logoutConfirmBtn) {
    logoutConfirmBtn.addEventListener('click', function () {
      logoutConfirmBtn.classList.add('is-leaving');
      // Сбрасываем цвет на дефолт при выходе
      localStorage.setItem(ACCENT_KEY, DEFAULT_ACCENT);
      localStorage.setItem(THEME_KEY, 'dark');
      setTimeout(function () {
        if (logoutForm) logoutForm.submit();
      }, 600);
    });
  }

  // ═══════════════════════════════════════════════════════════
  //  THEME CUSTOMIZER MODAL
  // ═══════════════════════════════════════════════════════════
  var tcModal    = document.getElementById('themeCustomizer');
  var tcOpenBtn  = document.getElementById('openThemeCustomizer');
  var tcX        = tcModal ? tcModal.querySelector('.tc-modal__x') : null;
  var tcBackdrop = tcModal ? tcModal.querySelector('.tc-modal__backdrop') : null;
  var tcSaveBtn  = document.getElementById('tcSave');
  var tcResetBtn = document.getElementById('tcReset');
  var tcPicker   = document.getElementById('tcColorPicker');

  function openCustomizer() {
    if (tcModal) tcModal.classList.add('is-open');
    if (accountDropdown) accountDropdown.classList.remove('open');
  }
  function closeCustomizer() {
    if (tcModal) tcModal.classList.remove('is-open');
  }

  if (tcOpenBtn)  tcOpenBtn.addEventListener('click', openCustomizer);
  if (tcX)        tcX.addEventListener('click', closeCustomizer);
  if (tcBackdrop) tcBackdrop.addEventListener('click', closeCustomizer);

  // Переключение тёмная/светлая
  document.querySelectorAll('.tc-theme-opt').forEach(function (btn) {
    btn.addEventListener('click', function () { applyTheme(btn.dataset.theme); });
  });

  // Пресеты цветов
  document.querySelectorAll('.tc-preset').forEach(function (sw) {
    sw.addEventListener('click', function () { applyAccent(sw.dataset.color); });
  });

  // Кастомный color picker — применяем сразу при выборе
  if (tcPicker) {
    tcPicker.addEventListener('input', function () { applyAccent(tcPicker.value); });
  }

  // Кнопка «Готово» — сохраняем на сервер (если авторизован) и закрываем
  if (tcSaveBtn) {
    tcSaveBtn.addEventListener('click', function () {
      var hex = localStorage.getItem(ACCENT_KEY) || DEFAULT_ACCENT;
      fetch('/AccountAuth/SaveAccentColor', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'RequestVerificationToken': getToken()
        },
        body: JSON.stringify({ color: hex })
      }).catch(function () { /* не авторизован — молча игнорируем */ });
      closeCustomizer();
    });
  }

  // Кнопка «Сбросить»
  if (tcResetBtn) {
    tcResetBtn.addEventListener('click', function () {
      applyAccent(DEFAULT_ACCENT);
      applyTheme('dark');
    });
  }

  // ═══════════════════════════════════════════════════════════
  //  SEARCH
  // ═══════════════════════════════════════════════════════════
  var searchInput = document.getElementById('search-input');
  var suggestions = document.getElementById('search-suggestions');
  var mockSuggestions = [
    { icon: 'fa-microchip',   text: 'Intel Core i9-14900K' },
    { icon: 'fa-cubes',       text: 'NVIDIA RTX 4090' },
    { icon: 'fa-memory',      text: 'DDR5 32GB Kingston' },
    { icon: 'fa-desktop',     text: 'Gaming сборка 2025' },
    { icon: 'fa-layer-group', text: 'Сборщик ПК' },
  ];

  if (searchInput && suggestions) {
    searchInput.addEventListener('focus', function () { showSuggestions(mockSuggestions); });
    searchInput.addEventListener('input', function (e) {
      var q = e.target.value.toLowerCase();
      showSuggestions(!q ? mockSuggestions : mockSuggestions.filter(function (s) {
        return s.text.toLowerCase().includes(q);
      }));
    });
    searchInput.addEventListener('blur', function () {
      setTimeout(function () { suggestions.classList.remove('open'); }, 150);
    });
  }

  function showSuggestions(items) {
    if (!suggestions) return;
    suggestions.innerHTML = items.map(function (s) {
      return '<div class="search-suggestion-item"><i class="fas ' + s.icon + '"></i><span>' + s.text + '</span></div>';
    }).join('');
    suggestions.classList.toggle('open', items.length > 0);
    suggestions.querySelectorAll('.search-suggestion-item').forEach(function (item) {
      item.addEventListener('click', function () {
        if (searchInput) searchInput.value = item.querySelector('span').textContent;
        suggestions.classList.remove('open');
      });
    });
  }

  // ═══════════════════════════════════════════════════════════
  //  BURGER MENU
  // ═══════════════════════════════════════════════════════════
  var burger   = document.querySelector('.burger-menu');
  var navLinks = document.querySelector('.nav-links');
  if (burger && navLinks) {
    burger.addEventListener('click', function () { navLinks.classList.toggle('mobile-open'); });
  }

  // ═══════════════════════════════════════════════════════════
  //  ACTIVE NAV LINK
  // ═══════════════════════════════════════════════════════════
  var path = window.location.pathname.toLowerCase();
  document.querySelectorAll('.nav-link').forEach(function (link) {
    var href = link.getAttribute('href');
    if (href && path.includes(href.split('/').pop().toLowerCase())) {
      link.classList.add('active');
    }
  });

  // === LOGOUT MODAL ===
  const logoutModal    = document.getElementById('logoutModal');
  const openLogout     = document.getElementById('openLogoutConfirm');
  const logoutCancel   = document.getElementById('logoutCancel');
  const logoutConfirmBtn = document.getElementById('logoutConfirm');
  const logoutForm     = document.getElementById('logout-form');
  const lgModalX       = logoutModal ? logoutModal.querySelector('.lg-modal__x') : null;
  const lgBackdrop     = logoutModal ? logoutModal.querySelector('.lg-modal__backdrop') : null;

  function openLogoutModal() {
    if (logoutModal) logoutModal.classList.add('is-open');
  }
  function closeLogoutModal() {
    if (logoutModal) logoutModal.classList.remove('is-open');
  }

  if (openLogout)       openLogout.addEventListener('click', openLogoutModal);
  if (logoutCancel)     logoutCancel.addEventListener('click', closeLogoutModal);
  if (lgModalX)         lgModalX.addEventListener('click', closeLogoutModal);
  if (lgBackdrop)       lgBackdrop.addEventListener('click', closeLogoutModal);
  if (logoutConfirmBtn) {
    logoutConfirmBtn.addEventListener('click', () => {
      logoutConfirmBtn.classList.add('is-leaving');
      setTimeout(() => {
        if (logoutForm) logoutForm.submit();
      }, 600);
    });
  }

  // === THEME CUSTOMIZER ===
  const ACCENT_KEY     = 'qg-accent';
  const DEFAULT_ACCENT = '#00f5a0';

  const tcModal        = document.getElementById('themeCustomizer');
  const openTcBtn      = document.getElementById('openThemeCustomizer');
  const tcX            = tcModal ? tcModal.querySelector('.tc-modal__x') : null;
  const tcBackdrop     = tcModal ? tcModal.querySelector('.tc-modal__backdrop') : null;
  const tcSave         = document.getElementById('tcSave');
  const tcReset        = document.getElementById('tcReset');
  const tcColorPicker  = document.getElementById('tcColorPicker');
  const tcColorHex     = document.getElementById('tcColorHex');
  const tcColorPreview = document.getElementById('tcColorPreview');
  const accentPreview  = document.getElementById('currentAccentPreview');

  function openTcModal() {
    if (!tcModal) return;
    // Sync current state into modal
    const currentTheme = document.documentElement.dataset.theme || 'dark';
    tcModal.querySelectorAll('.tc-theme-opt').forEach(btn => {
      btn.classList.toggle('is-active', btn.dataset.theme === currentTheme);
    });
    const currentAccent = getComputedStyle(document.documentElement).getPropertyValue('--accent').trim() || DEFAULT_ACCENT;
    if (tcColorPicker)  tcColorPicker.value  = currentAccent;
    if (tcColorHex)     tcColorHex.textContent = currentAccent;
    if (tcColorPreview) tcColorPreview.style.background = currentAccent;
    tcModal.classList.add('is-open');
  }

  function closeTcModal() {
    if (tcModal) tcModal.classList.remove('is-open');
  }

  function hexToRgb(hex) {
    const r = parseInt(hex.slice(1,3),16);
    const g = parseInt(hex.slice(3,5),16);
    const b = parseInt(hex.slice(5,7),16);
    return r+','+g+','+b;
  }

  function shade(hex, pct) {
    const n = parseInt(hex.slice(1),16);
    const amt = Math.round(2.55 * pct);
    const r = Math.min(255, Math.max(0, (n>>16)+amt));
    const g = Math.min(255, Math.max(0, ((n>>8)&0xff)+amt));
    const b = Math.min(255, Math.max(0, (n&0xff)+amt));
    return '#'+(r<16?'0':'')+r.toString(16)+(g<16?'0':'')+g.toString(16)+(b<16?'0':'')+b.toString(16);
  }

  function applyAccent(hex) {
    const s = document.documentElement.style;
    s.setProperty('--accent', hex);
    s.setProperty('--accent-rgb', hexToRgb(hex));
    s.setProperty('--accent-gradient', 'linear-gradient(135deg,'+hex+','+shade(hex,-10)+')');
    s.setProperty('--accent-hover', shade(hex,-12));
    if (accentPreview) accentPreview.style.background = hex;
    if (tcColorPicker)  tcColorPicker.value = hex;
    if (tcColorHex)     tcColorHex.textContent = hex;
    if (tcColorPreview) tcColorPreview.style.background = hex;
  }

  // Init accent from localStorage
  const savedAccent = localStorage.getItem(ACCENT_KEY);
  if (savedAccent) applyAccent(savedAccent);
  if (accentPreview) accentPreview.style.background = savedAccent || DEFAULT_ACCENT;

  if (openTcBtn)  openTcBtn.addEventListener('click', openTcModal);
  if (tcX)        tcX.addEventListener('click', closeTcModal);
  if (tcBackdrop) tcBackdrop.addEventListener('click', closeTcModal);

  // Theme buttons inside modal
  if (tcModal) {
    tcModal.querySelectorAll('.tc-theme-opt').forEach(btn => {
      btn.addEventListener('click', () => {
        tcModal.querySelectorAll('.tc-theme-opt').forEach(b => b.classList.remove('is-active'));
        btn.classList.add('is-active');
        applyTheme(btn.dataset.theme);
      });
    });

    // Color presets
    tcModal.querySelectorAll('.tc-preset').forEach(btn => {
      btn.addEventListener('click', () => applyAccent(btn.dataset.color));
    });
  }

  // Custom color picker
  if (tcColorPicker) {
    tcColorPicker.addEventListener('input', () => applyAccent(tcColorPicker.value));
  }

  // Save
  if (tcSave) {
    tcSave.addEventListener('click', () => {
      const hex = tcColorPicker ? tcColorPicker.value : DEFAULT_ACCENT;
      localStorage.setItem(ACCENT_KEY, hex);
      closeTcModal();
    });
  }

  // Reset
  if (tcReset) {
    tcReset.addEventListener('click', () => {
      applyTheme('dark');
      applyAccent(DEFAULT_ACCENT);
      localStorage.removeItem(ACCENT_KEY);
    });
  }

})();
