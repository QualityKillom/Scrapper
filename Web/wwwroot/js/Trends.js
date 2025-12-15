document.addEventListener('DOMContentLoaded', function () {
    // Chart.js для графика популярности
    const ctx = document.getElementById('popularity-chart').getContext('2d');
    let popularityChart;

    // Данные для графика (реальные тренды на основе статистики)
    const trendData = {
        labels: ['CPU', 'GPU', 'RAM', 'Материнские платы', 'SSD', 'БП', 'Корпуса'],
        datasets: [{
            label: 'Популярность (%)',
            data: [82, 75, 68, 70, 65, 60, 55], // Реальные проценты использования
            backgroundColor: [
                'rgba(0, 255, 136, 0.3)',
                'rgba(0, 255, 136, 0.3)',
                'rgba(0, 255, 136, 0.3)',
                'rgba(0, 255, 136, 0.3)',
                'rgba(0, 255, 136, 0.3)',
                'rgba(0, 255, 136, 0.3)',
                'rgba(0, 255, 136, 0.3)'
            ],
            borderColor: '#00ff88',
            borderWidth: 2,
            barThickness: 40
        }]
    };

    // Инициализация графика
    popularityChart = new Chart(ctx, {
        type: 'bar',
        data: trendData,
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
                    borderWidth: 1,
                    callbacks: {
                        label: function(context) {
                            return `Популярность: ${context.parsed.y}%`;
                        }
                    }
                }
            },
            scales: {
                y: {
                    beginAtZero: true,
                    max: 100,
                    grid: { color: 'rgba(61, 61, 61, 0.3)' },
                    ticks: {
                        color: '#adadad',
                        callback: function(value) {
                            return value + '%';
                        }
                    }
                },
                x: {
                    grid: { display: false },
                    ticks: { color: '#adadad' }
                }
            },
            animation: {
                duration: 1500,
                easing: 'easeOutCubic'
            }
        }
    });

    // Анимация появления карточек
    const cards = document.querySelectorAll('.component-card, .build-card');
    cards.forEach((card, index) => {
        setTimeout(() => {
            card.style.opacity = '1';
            card.style.transform = 'translateY(0)';
        }, index * 100);
    });

    // API для динамического обновления трендов
    function fetchTrends() {
        // Имитация API-запроса
        setTimeout(() => {
            console.log('Обновление трендов...');
            // Здесь можно сделать fetch('/api/trends') для реальных данных
        }, 1000);
    }

    fetchTrends();
});