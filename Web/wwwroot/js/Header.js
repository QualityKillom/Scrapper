(function() {
  'use strict';

  // === THEME ===
  const THEME_KEY = 'qg-theme';
  const themeToggle = document.querySelector('.theme-toggle');
  const themeIcon = themeToggle ? themeToggle.querySelector('i') : null;

  function applyTheme(theme) {
    document.documentElement.dataset.theme = theme;
    if (themeIcon) {
      themeIcon.className = theme === 'light' ? 'fas fa-sun' : 'fas fa-moon';
    }
    localStorage.setItem(THEME_KEY, theme);
  }

  const saved = localStorage.getItem(THEME_KEY);
  applyTheme(saved || 'dark');

  if (themeToggle) {
    themeToggle.addEventListener('click', () => {
      const current = document.documentElement.dataset.theme;
      applyTheme(current === 'dark' ? 'light' : 'dark');
    });
  }

  // === SCROLL EFFECT ===
  const header = document.querySelector('.header');
  if (header) {
    window.addEventListener('scroll', () => {
      header.classList.toggle('scrolled', window.scrollY > 10);
    }, { passive: true });
  }

  // === ACCOUNT DROPDOWN ===
  const accountToggle = document.querySelector('.account-toggle');
  const accountDropdown = document.querySelector('.account-dropdown');
  if (accountToggle && accountDropdown) {
    accountToggle.addEventListener('click', (e) => {
      e.stopPropagation();
      accountDropdown.classList.toggle('open');
    });
    document.addEventListener('click', () => accountDropdown.classList.remove('open'));
    accountDropdown.addEventListener('click', e => e.stopPropagation());
  }

  // === SEARCH ===
  const searchInput = document.getElementById('search-input');
  const suggestions = document.getElementById('search-suggestions');

  const mockSuggestions = [
    { icon: 'fa-microchip', text: 'Intel Core i9-14900K' },
    { icon: 'fa-cubes', text: 'NVIDIA RTX 4090' },
    { icon: 'fa-memory', text: 'DDR5 32GB Kingston' },
    { icon: 'fa-desktop', text: 'Gaming сборка 2025' },
    { icon: 'fa-layer-group', text: 'Сборщик ПК' },
  ];

  if (searchInput && suggestions) {
    searchInput.addEventListener('focus', () => {
      if (searchInput.value.length >= 0) showSuggestions(mockSuggestions);
    });
    searchInput.addEventListener('input', (e) => {
      const q = e.target.value.toLowerCase();
      if (!q) { showSuggestions(mockSuggestions); return; }
      const filtered = mockSuggestions.filter(s => s.text.toLowerCase().includes(q));
      showSuggestions(filtered);
    });
    searchInput.addEventListener('blur', () => {
      setTimeout(() => suggestions.classList.remove('open'), 150);
    });
  }

  function showSuggestions(items) {
    if (!suggestions) return;
    suggestions.innerHTML = items.map(s =>
      `<div class="search-suggestion-item"><i class="fas ${s.icon}"></i><span>${s.text}</span></div>`
    ).join('');
    suggestions.classList.toggle('open', items.length > 0);
    suggestions.querySelectorAll('.search-suggestion-item').forEach(item => {
      item.addEventListener('click', () => {
        if (searchInput) searchInput.value = item.querySelector('span').textContent;
        suggestions.classList.remove('open');
      });
    });
  }

  // === BURGER MENU ===
  const burger = document.querySelector('.burger-menu');
  const navLinks = document.querySelector('.nav-links');
  if (burger && navLinks) {
    burger.addEventListener('click', () => navLinks.classList.toggle('mobile-open'));
  }

  // === ACTIVE NAV LINK ===
  const path = window.location.pathname.toLowerCase();
  document.querySelectorAll('.nav-link').forEach(link => {
    const href = link.getAttribute('href');
    if (href && path.includes(href.split('/').pop().toLowerCase())) {
      link.classList.add('active');
    }
  });
})();
