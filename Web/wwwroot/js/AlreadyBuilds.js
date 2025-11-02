document.addEventListener('DOMContentLoaded', function () {
    // Chart.js для графиков производительности
    const charts = document.querySelectorAll('.perf-chart');
    charts.forEach(chart => {
        const scores = JSON.parse(chart.dataset.scores);
        new Chart(chart, {
            type: 'radar',
            data: {
                labels: ['Cinebench', '3DMark', 'FPS'],
                datasets: [{
                    label: 'Производительность',
                    data: scores,
                    backgroundColor: 'rgba(0, 255, 136, 0.3)',
                    borderColor: '#00ff88',
                    borderWidth: 2,
                    pointBackgroundColor: '#00ff88',
                    pointBorderColor: '#1a1a1a',
                    pointRadius: 5,
                    pointHoverRadius: 8
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { display: false },
                    tooltip: {
                        backgroundColor: 'rgba(26, 26, 26, 0.95)',
                        titleColor: '#ffffff',
                        bodyColor: '#ffffff',
                        borderColor: '#00ff88',
                        borderWidth: 1,
                        cornerRadius: 8
                    }
                },
                scales: {
                    r: {
                        beginAtZero: true,
                        grid: { color: 'rgba(61, 61, 61, 0.4)' },
                        ticks: { display: false },
                        pointLabels: {
                            color: '#b0bec5',
                            font: { size: 11, family: 'Unbounded' }
                        }
                    }
                }
            }
        });
    });

    // Фильтры
    const categoryFilter = document.getElementById('category-filter');
    const priceFilter = document.getElementById('price-filter');
    const searchInput = document.getElementById('search-builds');
    const buildCards = document.querySelectorAll('.build-card');

    function filterBuilds() {
        const category = categoryFilter.value;
        const priceRange = priceFilter.value;
        const search = searchInput.value.toLowerCase();

        buildCards.forEach(card => {
            const cardCategory = card.dataset.category;
            const cardPrice = parseInt(card.dataset.price);
            const components = card.dataset.components.toLowerCase();

            const categoryMatch = category === 'all' || cardCategory === category;
            let priceMatch = true;
            if (priceRange !== 'all') {
                const [min, max] = priceRange.split('-').map(v => parseInt(v) || Infinity);
                priceMatch = cardPrice >= min && (max ? cardPrice <= max : true);
            }
            const searchMatch = search === '' || components.includes(search);

            card.style.display = categoryMatch && priceMatch && searchMatch ? 'block' : 'none';
            if (categoryMatch && priceMatch && searchMatch) {
                card.style.animation = 'fadeInUp 0.6s ease-out';
            }
        });
    }

    categoryFilter.addEventListener('change', filterBuilds);
    priceFilter.addEventListener('change', filterBuilds);
    searchInput.addEventListener('input', filterBuilds);

    // Модальное окно
    const modal = document.getElementById('build-details-modal');
    const modalOverlay = document.getElementById('modal-overlay');
    const modalTitle = document.getElementById('modal-build-title');
    const modalSpecs = document.getElementById('modal-build-specs');
    const modalSelectBtn = document.getElementById('modal-select-build');
    let modalChart;

    document.querySelectorAll('.btn-details').forEach(btn => {
        btn.addEventListener('click', function() {
            const buildId = this.dataset.buildId;
            const card = document.querySelector(`.build-card[data-build-id="${buildId}"]`);
            const title = card.querySelector('h3').textContent;
            const specs = card.querySelector('.build-specs ul').innerHTML;
            const scores = JSON.parse(card.querySelector('.perf-chart').dataset.scores);

            modalTitle.textContent = title;
            modalSpecs.innerHTML = specs;
            modalSelectBtn.href = card.querySelector('.btn-primary').href;

            // График в модальном окне
            if (modalChart) modalChart.destroy();
            modalChart = new Chart(document.getElementById('modal-perf-chart'), {
                type: 'radar',
                data: {
                    labels: ['Cinebench', '3DMark', 'FPS'],
                    datasets: [{
                        label: 'Производительность',
                        data: scores,
                        backgroundColor: 'rgba(0, 255, 136, 0.3)',
                        borderColor: '#00ff88',
                        borderWidth: 2,
                        pointBackgroundColor: '#00ff88',
                        pointBorderColor: '#1a1a1a',
                        pointRadius: 5,
                        pointHoverRadius: 8
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: { display: false },
                        tooltip: {
                            backgroundColor: 'rgba(26, 26, 26, 0.95)',
                            titleColor: '#ffffff',
                            bodyColor: '#ffffff',
                            borderColor: '#00ff88',
                            borderWidth: 1,
                            cornerRadius: 8
                        }
                    },
                    scales: {
                        r: {
                            beginAtZero: true,
                            grid: { color: 'rgba(61, 61, 61, 0.4)' },
                            ticks: { display: false },
                            pointLabels: {
                                color: '#b0bec5',
                                font: { size: 11, family: 'Unbounded' }
                            }
                        }
                    }
                }
            });

            modal.classList.add('show');
            modalOverlay.classList.add('show');
        });
    });

    document.getElementById('modal-close-btn').addEventListener('click', closeModal);
    modalOverlay.addEventListener('click', closeModal);

    function closeModal() {
        modal.classList.remove('show');
        modalOverlay.classList.remove('show');
        if (modalChart) modalChart.destroy();
    }

    // API для загрузки сборок
    function fetchBuilds() {
        // Имитация API-запроса
        setTimeout(() => {
            console.log('Загрузка сборок...');
            // fetch('/api/builds') для реальных данных
            buildCards.forEach((card, index) => {
                card.style.animationDelay = `${index * 0.1}s`;
                card.style.animation = 'fadeInUp 0.6s ease-out';
            });
        }, 500);
    }

    fetchBuilds();
});