document.addEventListener('DOMContentLoaded', function () {
    // Chart.js для графиков
    const ctx = document.getElementById('benchmark-chart').getContext('2d');
    let benchmarkChart;

    // Тестовые данные
    const testData = {
        cinebench: {
            name: 'Cinebench R23',
            cpu: { min: 500, max: 3500 },
            gpu: { min: 0, max: 500 },
            description: 'Многопоточный тест CPU'
        },
        '3dmark': {
            name: '3DMark Time Spy',
            cpu: { min: 3000, max: 15000 },
            gpu: { min: 2000, max: 20000 },
            description: 'Графический тест GPU'
        },
        blender: {
            name: 'Blender BMW Render',
            cpu: { min: 100, max: 800 },
            gpu: { min: 200, max: 2000 },
            description: 'Рендеринг 3D сцены'
        },
        gaming: {
            name: 'Gaming FPS (1080p Ultra)',
            cpu: { min: 30, max: 200 },
            gpu: { min: 20, max: 250 },
            description: 'Средний FPS в играх'
        }
    };

    // Текущая сборка (можно получать из сессии или БД)
    let currentBuild = {
        cpu: 'Intel Core i5-13400F',
        gpu: 'NVIDIA RTX 3060',
        ram: '16GB DDR4 3200MHz'
    };

    let currentTest = 'cinebench';
    let testResults = null;

    // Инициализация
    initBuildPreview();
    initTestTabs();
    createEmptyChart();

    // Инициализация предпросмотра сборки
    function initBuildPreview() {
        document.getElementById('bench-cpu').textContent = currentBuild.cpu || '—';
        document.getElementById('bench-gpu').textContent = currentBuild.gpu || '—';
        document.getElementById('bench-ram').textContent = currentBuild.ram || '—';
    }

    // Табы тестов
    function initTestTabs() {
        document.querySelectorAll('.test-tab').forEach(tab => {
            tab.addEventListener('click', function() {
                document.querySelectorAll('.test-tab').forEach(t => t.classList.remove('active'));
                this.classList.add('active');

                currentTest = this.dataset.test;
                updateTestInfo();
            });
        });
    }

    // Обновление информации о тесте
    function updateTestInfo() {
        const test = testData[currentTest];
        // Можно обновить UI с описанием теста
        console.log(`Тест: ${test.name}`);
    }

    // Создание пустого графика
    function createEmptyChart() {
        benchmarkChart = new Chart(ctx, {
            type: 'line',
            data: {
                labels: ['Начало', '25%', '50%', '75%', 'Конец'],
                datasets: [{
                    label: 'Производительность',
                    data: [0, 0, 0, 0, 0],
                    borderColor: '#00ff88',
                    backgroundColor: 'rgba(0, 255, 136, 0.1)',
                    borderWidth: 2,
                    fill: true,
                    tension: 0.4,
                    pointBackgroundColor: '#00ff88',
                    pointBorderColor: '#1a1a1a',
                    pointRadius: 6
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
                    y: {
                        beginAtZero: true,
                        grid: { color: 'rgba(61, 61, 61, 0.3)' },
                        ticks: { color: '#adadad' }
                    },
                    x: {
                        grid: { color: 'rgba(61, 61, 61, 0.3)' },
                        ticks: { color: '#adadad' }
                    }
                }
            }
        });
    }

    // Запуск бенчмарка
    document.getElementById('run-benchmark').addEventListener('click', function() {
        const btn = this;
        const test = testData[currentTest];

        // Анимация "загрузки"
        btn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> Тестирование...';
        btn.disabled = true;

        // Имитация теста (3-5 секунд)
        const testDuration = Math.random() * 2000 + 3000;

        setTimeout(() => {
            // Генерация результатов
            const cpuScore = Math.random() * (test.cpu.max - test.cpu.min) + test.cpu.min;
            const gpuScore = currentTest === 'cinebench' ? 0 : Math.random() * (test.gpu.max - test.gpu.min) + test.gpu.min;
            const overallScore = Math.round(cpuScore + gpuScore);

            testResults = {
                test: currentTest,
                cpu: Math.round(cpuScore),
                gpu: Math.round(gpuScore),
                overall: overallScore,
                time: Math.round(testDuration / 1000),
                rank: Math.floor(Math.random() * 100) + 1
            };

            // Обновление UI
            updateResults(testResults);
            showResultsModal(testResults);

            // Восстановление кнопки
            btn.innerHTML = '<i class="fas fa-play"></i> Запустить тест';
            btn.disabled = false;

            // Анимация графика
            animateChart(overallScore);

        }, testDuration);
    });

    // Обновление результатов
    function updateResults(results) {
        // Общий балл
        const scoreCircle = document.getElementById('overall-score');
        const scoreValue = scoreCircle.querySelector('.score-value');
        scoreValue.textContent = results.overall;
        scoreCircle.classList.add('animate');

        setTimeout(() => scoreCircle.classList.remove('animate'), 1500);

        // Детальные метрики
        document.getElementById('cpu-score').textContent = results.cpu;
        document.getElementById('gpu-score').textContent = results.gpu;
        document.getElementById('test-time').textContent = `${results.time}s`;
        document.getElementById('temperature').textContent = `${Math.round(Math.random() * 20 + 45)}°C`;

        // Ранг
        const rankPercent = Math.max(0, Math.min(100, (100 - results.rank)));
        document.getElementById('rank-text').textContent = `${results.rank}th`;
        document.getElementById('rank-fill').style.width = rankPercent + '%';

        // Показать сравнение
        document.getElementById('comparison-section').style.display = 'block';
    }

    // Анимация графика
    function animateChart(finalValue) {
        const steps = 50;
        const increment = finalValue / steps;
        let current = 0;

        const timer = setInterval(() => {
            current += increment;
            if (current >= finalValue) {
                current = finalValue;
                clearInterval(timer);
            }

            benchmarkChart.data.datasets[0].data = [
                0,
                current * 0.3,
                current * 0.6,
                current * 0.85,
                current
            ];
            benchmarkChart.update('none');

            document.querySelector('.chart-container').classList.add('animate');
        }, 50);

        setTimeout(() => {
            document.querySelector('.chart-container').classList.remove('animate');
        }, 2500);
    }

    // Модальное окно результатов
    function showResultsModal(results) {
        document.getElementById('modal-test-name').textContent = testData[results.test].name;
        document.getElementById('modal-score').textContent = `${results.overall} PTS`;
        document.getElementById('modal-time').textContent = `${results.time}s`;
        document.getElementById('modal-rank').textContent = `${results.rank} место`;

        document.getElementById('results-modal').classList.add('show');
        document.getElementById('modal-overlay').classList.add('show');
    }

    // Закрытие модального окна
    document.querySelector('.modal-close').addEventListener('click', closeModal);
    document.getElementById('modal-overlay').addEventListener('click', closeModal);

    function closeModal() {
        document.getElementById('results-modal').classList.remove('show');
        document.getElementById('modal-overlay').classList.remove('show');
    }

    // Сохранение результата
    document.getElementById('save-result').addEventListener('click', function() {
        // Здесь можно отправить на сервер
        console.log('Сохранение результата:', testResults);
        alert('Результат сохранён в профиль!');
        closeModal();
    });

    // Дополнительные функции
    document.getElementById('compare-btn').addEventListener('click', function() {
        // Логика сравнения
        console.log('Сравнение сборок');
    });

    document.getElementById('clear-results').addEventListener('click', function() {
        // Очистка результатов
        testResults = null;
        document.getElementById('overall-score').querySelector('.score-value').textContent = '0';
        document.getElementById('cpu-score').textContent = '0';
        document.getElementById('gpu-score').textContent = '0';
        document.getElementById('test-time').textContent = '0:00';
        document.getElementById('rank-text').textContent = '—';
        document.getElementById('rank-fill').style.width = '0%';
        document.getElementById('comparison-section').style.display = 'none';

        benchmarkChart.data.datasets[0].data = [0, 0, 0, 0, 0];
        benchmarkChart.update();
    });
});