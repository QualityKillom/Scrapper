document.addEventListener('DOMContentLoaded', function () {
    // Бургер-меню
    const burgerMenu = document.querySelector('.burger-menu');
    const navLinks = document.querySelector('.nav-links');

    if (burgerMenu && navLinks) {
        burgerMenu.addEventListener('click', function (event) {
            event.stopPropagation(); // Предотвращаем всплытие
            navLinks.classList.toggle('active');
            this.querySelector('i').classList.toggle('fa-bars');
            this.querySelector('i').classList.toggle('fa-times');
        });
    } else {
        console.warn('Burger menu or nav links not found');
    }

    // Выпадающее меню аккаунта
    const accountToggle = document.querySelector('.account-toggle');
    const accountDropdown = document.querySelector('.account-dropdown');

    if (accountToggle && accountDropdown) {
        accountToggle.addEventListener('click', function (event) {
            event.stopPropagation(); // Предотвращаем всплытие
            accountDropdown.classList.toggle('show');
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
        searchInput.addEventListener('input', function () {
            const query = this.value.trim();
            if (query.length > 1) {
                fetch(`/api/search?q=${encodeURIComponent(query)}`)
                    .then(res => res.json())
                    .then(results => {
                        searchSuggestions.innerHTML = '';
                        if (results.length) {
                            results.forEach(item => {
                                const suggestion = document.createElement('a');
                                suggestion.href = `/Catalog/Details/${item.id}`;
                                suggestion.textContent = item.name;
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
        guideSearch.addEventListener('input', function () {
            const query = this.value.trim().toLowerCase();
            if (query.length > 1) {
                const sections = document.querySelectorAll('.guide-section');
                const suggestions = [];
                sections.forEach(section => {
                    const title = section.querySelector('.section-title').textContent.toLowerCase();
                    const headers = section.querySelectorAll('.accordion-header');
                    headers.forEach(header => {
                        const headerText = header.textContent.toLowerCase();
                        if (headerText.includes(query) || title.includes(query)) {
                            suggestions.push({
                                text: headerText,
                                id: section.id,
                                header: header
                            });
                        }
                    });
                });

                guideSuggestions.innerHTML = '';
                if (suggestions.length) {
                    suggestions.forEach(suggestion => {
                        const suggestionLink = document.createElement('a');
                        suggestionLink.href = `#${suggestion.id}`;
                        suggestionLink.textContent = suggestion.text;
                        suggestionLink.addEventListener('click', (e) => {
                            e.preventDefault(); // Предотвращаем стандартный переход
                            suggestion.header.click();
                            window.location.hash = suggestion.id; // Обновляем хэш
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
    }

    // Аккордеон
    document.querySelectorAll('.accordion-header').forEach(header => {
        header.addEventListener('click', function (event) {
            event.stopPropagation(); // Предотвращаем всплытие
            const content = this.nextElementSibling;
            const isOpen = content.classList.contains('show');

            // Закрыть все открытые
            document.querySelectorAll('.accordion-content.show').forEach(openContent => {
                openContent.classList.remove('show');
                openContent.previousElementSibling.classList.remove('active');
            });

            // Открыть текущий, если не был открыт
            if (!isOpen) {
                content.classList.add('show');
                this.classList.add('active');
            }
        });
    });

    // Фиксированная навигация в руководстве
    const guideControls = document.getElementById('guide-controls');
    if (guideControls) {
        const offsetTop = guideControls.offsetTop;
        window.addEventListener('scroll', function () {
            guideControls.classList.toggle('sticky', window.scrollY > offsetTop);
        });
    }

    // Активная ссылка в навигации руководства
    const navLinksGuide = document.querySelectorAll('.guide-nav .nav-link');
    const sections = document.querySelectorAll('.guide-section');

    window.addEventListener('scroll', function () {
        let current = '';
        sections.forEach(section => {
            const sectionTop = section.offsetTop;
            if (window.scrollY >= sectionTop - 100) {
                current = section.getAttribute('id');
            }
        });

        navLinksGuide.forEach(link => {
            link.classList.remove('active');
            if (link.getAttribute('href').substring(1) === current) {
                link.classList.add('active');
            }
        });
    });

    // Активная ссылка в Header и дебаг кликов
    const currentPath = window.location.pathname.toLowerCase();
    document.querySelectorAll('.nav-link').forEach(link => {
        const linkPath = link.getAttribute('href').toLowerCase();
        if (currentPath.includes(linkPath)) {
            link.classList.add('active');
        }
        // Дебаг кликов
        link.addEventListener('click', function (e) {
            console.log(`Nav link clicked: ${this.href}`);
        });
    });

    // Счётчик корзины
    function updateCartCount() {
        const cart = JSON.parse(localStorage.getItem('cart')) || [];
        const cartCount = document.getElementById('cart-count');
        if (cartCount) {
            cartCount.textContent = cart.length;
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
        });
    }

    // Эффект прокрутки для Header
    const header = document.querySelector('.header');
    if (header) {
        window.addEventListener('scroll', function () {
            header.classList.toggle('scrolled', window.scrollY > 50);
        });
    }
});