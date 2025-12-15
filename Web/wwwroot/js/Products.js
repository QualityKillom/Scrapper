document.addEventListener('DOMContentLoaded', function () {
    // Chart.js для графиков производительности
    const charts = document.querySelectorAll('.perf-chart');
    charts.forEach(chart => {
        const scores = JSON.parse(chart.dataset.scores); // [Cinebench/Other, Blender, FPS]
        new Chart(chart, {
            type: 'radar',
            data: {
                labels: ['Cinebench', 'Blender', 'FPS'],
                datasets: [{
                    label: 'Производительность',
                    data: scores,
                    backgroundColor: 'rgba(0, 255, 136, 0.2)',
                    borderColor: '#00ff88',
                    borderWidth: 2,
                    pointBackgroundColor: '#00ff88',
                    pointBorderColor: '#1a1a1a',
                    pointRadius: 4
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        backgroundColor: 'rgba(26, 26, 26, 0.9)',
                        titleColor: '#e0e0e0',
                        bodyColor: '#e0e0e0',
                        borderColor: '#00ff88',
                        borderWidth: 1
                    }
                },
                scales: {
                    r: {
                        beginAtZero: true,
                        grid: { color: 'rgba(61, 61, 61, 0.3)' },
                        ticks: { display: false },
                        pointLabels: { color: '#adadad', font: { size: 10 } }
                    }
                }
            }
        });
    });

    // Фильтры и поиск
    const searchInput = document.getElementById('product-search');
    const categoryFilter = document.getElementById('category-filter');
    const priceFilter = document.getElementById('price-filter');
    const productCards = document.querySelectorAll('.product-card');

    function filterProducts() {
        const query = searchInput.value.toLowerCase();
        const category = categoryFilter.value;
        const priceRange = priceFilter.value;

        productCards.forEach(card => {
            const name = card.dataset.name.toLowerCase();
            const cardCategory = card.dataset.category;
            const cardPrice = parseInt(card.dataset.price);

            const nameMatch = name.includes(query);
            const categoryMatch = category === 'all' || cardCategory === category;
            let priceMatch = true;
            if (priceRange !== 'all') {
                const [min, max] = priceRange.split('-').map(v => parseInt(v) || Infinity);
                priceMatch = cardPrice >= min && (max ? cardPrice <= max : true);
            }

            card.style.display = nameMatch && categoryMatch && priceMatch ? 'block' : 'none';
        });
    }

    searchInput.addEventListener('input', filterProducts);
    categoryFilter.addEventListener('change', filterProducts);
    priceFilter.addEventListener('change', filterProducts);

    // Сравнение
    let compareItems = [];
    const compareBtn = document.getElementById('compare-btn');
    const compareCount = document.getElementById('compare-count');
    const compareModal = document.getElementById('compare-modal');
    const modalOverlay = document.getElementById('modal-overlay');
    const compareTableBody = document.getElementById('compare-table-body');
    let compareChart;

    document.querySelectorAll('.btn-compare-toggle').forEach(btn => {
        btn.addEventListener('click', function() {
            const id = this.dataset.id;
            const card = document.querySelector(`.product-card[data-id="${id}"]`);
            const isActive = this.classList.contains('active');

            if (!isActive && compareItems.length < 3) {
                compareItems.push({
                    id,
                    name: card.dataset.name,
                    category: card.dataset.category,
                    price: card.dataset.price,
                    specs: card.querySelector('.product-info p').textContent,
                    scores: JSON.parse(card.querySelector('.perf-chart').dataset.scores)
                });
                this.classList.add('active');
            } else if (isActive) {
                compareItems = compareItems.filter(item => item.id !== id);
                this.classList.remove('active');
            }

            compareCount.textContent = compareItems.length;
            compareBtn.disabled = compareItems.length < 2;
            compareBtn.classList.toggle('enabled', compareItems.length >= 2);
        });
    });

    compareBtn.addEventListener('click', function() {
        if (compareItems.length < 2) return;

        // Заполнить таблицу
        document.getElementById('compare-item-1').textContent = compareItems[0]?.name || '—';
        document.getElementById('compare-item-2').textContent = compareItems[1]?.name || '—';
        document.getElementById('compare-item-3').textContent = compareItems[2]?.name || '—';

        compareTableBody.innerHTML = `
            <tr><td>Категория</td><td>${compareItems[0]?.category || '—'}</td><td>${compareItems[1]?.category || '—'}</td><td>${compareItems[2]?.category || '—'}</td></tr>
            <tr><td>Цена</td><td>${compareItems[0]?.price || '—'} ₽</td><td>${compareItems[1]?.price || '—'} ₽</td><td>${compareItems[2]?.price || '—'} ₽</td></tr>
            <tr><td>Характеристики</td><td>${compareItems[0]?.specs || '—'}</td><td>${compareItems[1]?.specs || '—'}</td><td>${compareItems[2]?.specs || '—'}</td></tr>
        `;

        // График сравнения
        if (compareChart) compareChart.destroy();
        compareChart = new Chart(document.getElementById('compare-chart'), {
            type: 'radar',
            data: {
                labels: ['Cinebench', 'Blender', 'FPS'],
                datasets: compareItems.map((item, index) => ({
                    label: item.name,
                    data: item.scores,
                    backgroundColor: `rgba(0, 255, 136, ${0.2 - index * 0.05})`,
                    borderColor: ['#00ff88', '#ff3d3d', '#00ccff'][index],
                    borderWidth: 2,
                    pointBackgroundColor: ['#00ff88', '#ff3d3d', '#00ccff'][index],
                    pointBorderColor: '#1a1a1a',
                    pointRadius: 4
                }))
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { position: 'top', labels: { color: '#e0e0e0' } },
                    tooltip: {
                        backgroundColor: 'rgba(26, 26, 26, 0.9)',
                        titleColor: '#e0e0e0',
                        bodyColor: '#e0e0e0',
                        borderColor: '#00ff88',
                        borderWidth: 1
                    }
                },
                scales: {
                    r: {
                        beginAtZero: true,
                        grid: { color: 'rgba(61, 61, 61, 0.3)' },
                        ticks: { display: false },
                        pointLabels: { color: '#adadad', font: { size: 12 } }
                    }
                }
            }
        });

        compareModal.classList.add('show');
        modalOverlay.classList.add('show');
    });

    document.getElementById('clear-compare').addEventListener('click', function() {
        compareItems = [];
        compareCount.textContent = '0';
        compareBtn.disabled = true;
        compareBtn.classList.remove('enabled');
        document.querySelectorAll('.btn-compare-toggle').forEach(btn => btn.classList.remove('active'));
        closeModal();
    });

    document.getElementById('modal-close-btn').addEventListener('click', closeModal);
    modalOverlay.addEventListener('click', closeModal);

    function closeModal() {
        compareModal.classList.remove('show');
        modalOverlay.classList.remove('show');
    }

    // Добавление в сборку
    document.querySelectorAll('.btn-add-to-build').forEach(btn => {
        btn.addEventListener('click', function() {
            const id = this.dataset.id;
            // Сохранение в localStorage или отправка в Builder
            const build = JSON.parse(localStorage.getItem('currentBuild')) || {};
            build[this.closest('.product-card').dataset.category] = id;
            localStorage.setItem('currentBuild', JSON.stringify(build));
            alert('Компонент добавлен в сборку!');
            // Можно перенаправить: window.location.href = '/Builder';
        });
    });

    // API для загрузки продуктов
    function fetchProducts() {
        // Имитация API-запроса
        setTimeout(() => {
            console.log('Загрузка продуктов...');
            // fetch('/api/products') для реальных данных
        }, 1000);
    }

    fetchProducts();
});