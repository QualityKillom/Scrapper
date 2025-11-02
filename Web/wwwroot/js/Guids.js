document.addEventListener('DOMContentLoaded', function () {
    // Бургер-меню
    const burgerMenu = document.querySelector('.burger-menu');
    const navLinks = document.querySelector('.nav-links');
    if (burgerMenu && navLinks) {
        burgerMenu.addEventListener('click', function (e) {
            e.stopPropagation(); // Предотвращаем всплытие события
            navLinks.classList.toggle('active');
            this.querySelector('i').classList.toggle('fa-bars');
            this.querySelector('i').classList.toggle('fa-times');
            console.log('Burger menu toggled:', navLinks.classList.contains('active'));
        });
    } else {
        console.warn('Burger menu or nav links not found');
    }

    // Выпадающее меню аккаунта
    const accountToggle = document.querySelector('.account-toggle');
    const accountDropdown = document.querySelector('.account-dropdown');
    if (accountToggle && accountDropdown) {
        accountToggle.addEventListener('click', function (e) {
            e.stopPropagation();
            accountDropdown.classList.toggle('show');
            console.log('Account dropdown toggled:', accountDropdown.classList.contains('show'));
        });
        document.addEventListener('click', function (e) {
            if (!accountToggle.contains(e.target) && !accountDropdown.contains(e.target)) {
                accountDropdown.classList.remove('show');
            }
        });
    } else {
        console.warn('Account toggle or dropdown not found');
    }

    // Поиск в Header
    const searchInput = document.getElementById('search-input');
    const searchSuggestions = document.getElementById('search-suggestions');
    if (searchInput && searchSuggestions) {
        searchInput.addEventListener('input', function (e) {
            e.stopPropagation(); // Предотвращаем всплытие
            const query = this.value.trim();
            if (query.length > 1) {
                fetch(`/api/search?q=${encodeURIComponent(query)}`)
                    .then(res => {
                        if (!res.ok) throw new Error(`Search API error: ${res.status}`);
                        return res.json();
                    })
                    .then(results => {
                        searchSuggestions.innerHTML = '';
                        if (results.length) {
                            results.forEach(item => {
                                const suggestion = document.createElement('a');
                                suggestion.href = `/Catalog/Details/${item.id}`;
                                suggestion.textContent = item.name;
                                suggestion.addEventListener('click', () => {
                                    console.log(`Search suggestion clicked: ${item.name}`);
                                });
                                searchSuggestions.appendChild(suggestion);
                            });
                            searchSuggestions.classList.add('show');
                        } else {
                            searchSuggestions.classList.remove('show');
                        }
                    })
                    .catch(err => {
                        console.error('Search error:', err);
                        searchSuggestions.classList.remove('show');
                    });
            } else {
                searchSuggestions.classList.remove('show');
            }
        });

        searchInput.addEventListener('keypress', function (e) {
            if (e.key === 'Enter') {
                const query = this.value.trim();
                if (query) {
                    console.log(`Search submitted: ${query}`);
                    window.location.href = `/Catalog?search=${encodeURIComponent(query)}`;
                }
            }
        });
    } else {
        console.warn('Search input or suggestions not found');
    }

    // Поиск в руководстве
    const guideSearch = document.getElementById('guide-search');
    const guideSuggestions = document.getElementById('guide-search-suggestions');
    if (guideSearch && guideSuggestions) {
        guideSearch.addEventListener('input', function (e) {
            e.stopPropagation(); // Предотвращаем всплытие
            const query = this.value.trim().toLowerCase();
            guideSuggestions.innerHTML = '';
            if (query.length > 1) {
                const sections = document.querySelectorAll('.guide-section');
                const suggestions = [];
                sections.forEach(section => {
                    const title = section.querySelector('.section-title').textContent.toLowerCase();
                    const headers = section.querySelectorAll('.accordion-header');
                    headers.forEach(header => {
                        const headerText = header.textContent.toLowerCase();
                        if (headerText.includes(query) || title.includes(query)) {
                            suggestions.push({ text: headerText, id: section.id, header });
                        }
                    });
                });
                if (suggestions.length) {
                    suggestions.forEach(suggestion => {
                        const suggestionLink = document.createElement('a');
                        suggestionLink.href = `#${suggestion.id}`;
                        suggestionLink.textContent = suggestion.text;
                        suggestionLink.addEventListener('click', (e) => {
                            e.preventDefault();
                            suggestion.header.click();
                            window.location.hash = suggestion.id;
                            console.log(`Guide suggestion clicked: ${suggestion.text}`);
                        });
                        guideSuggestions.appendChild(suggestionLink);
                    });
                    guideSuggestions.classList.add('show');
                } else {
                    guideSuggestions.classList.remove('show');
                }
            } else {
                guideSuggestions.classList.remove('show');
            }
        });
    } else {
        console.warn('Guide search or suggestions not found');
    }

    // Аккордеон
    document.querySelectorAll('.accordion-header').forEach(header => {
        header.addEventListener('click', function (e) {
            e.stopPropagation(); // Предотвращаем всплытие
            const content = this.nextElementSibling;
            const isOpen = content.classList.contains('active');
            document.querySelectorAll('.accordion-content.active').forEach(openContent => {
                openContent.classList.remove('active');
                openContent.previousElementSibling.classList.remove('active');
            });
            if (!isOpen) {
                content.classList.add('active');
                this.classList.add('active');
                console.log(`Accordion opened: ${this.textContent}`);
            }
        });
    });

    // Активная ссылка в Header и дебаг
    const currentPath = window.location.pathname.toLowerCase();
    document.querySelectorAll('.nav-link').forEach(link => {
        const linkPath = link.getAttribute('href')?.toLowerCase();
        if (linkPath && currentPath.includes(linkPath)) {
            link.classList.add('active');
        }
        link.addEventListener('click', function (e) {
            console.log(`Nav link clicked: ${this.href}`);
            // Проверяем, существует ли href
            if (!this.href || this.href === '#') {
                e.preventDefault();
                console.warn(`Invalid link href: ${this.href}`);
            }
        });
    });

    // Счётчик корзины
    function updateCartCount() {
        const cart = JSON.parse(localStorage.getItem('cart')) || [];
        const cartCount = document.getElementById('cart-count');
        if (cartCount) {
            cartCount.textContent = cart.length;
            console.log(`Cart count updated: ${cart.length}`);
        }
    }
    updateCartCount();

    // Переключатель тем
    const themeToggle = document.querySelector('.theme-toggle');
    if (themeToggle) {
        const currentTheme = localStorage.getItem('theme') || 'dark';
        document.documentElement.setAttribute('data-theme', currentTheme);
        themeToggle.querySelector('i').classList.add(currentTheme === 'dark' ? 'fa-moon' : 'fa-sun');
        themeToggle.addEventListener('click', function () {
            const newTheme = document.documentElement.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
            document.documentElement.setAttribute('data-theme', newTheme);
            localStorage.setItem('theme', newTheme);
            this.querySelector('i').classList.toggle('fa-moon', newTheme === 'dark');
            this.querySelector('i').classList.toggle('fa-sun', newTheme === 'light');
            console.log(`Theme switched to: ${newTheme}`);
        });
    } else {
        console.warn('Theme toggle not found');
    }

    // Дебаг кликов по всему документу
    document.addEventListener('click', function (e) {
        const target = e.target.closest('a');
        if (target && target.classList.contains('nav-link')) {
            console.log(`Document-level nav-link click: ${target.href}`);
        }
    });
});