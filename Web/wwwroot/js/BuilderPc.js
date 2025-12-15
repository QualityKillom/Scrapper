document.addEventListener('DOMContentLoaded', function () {
    const slots = document.querySelectorAll('.component-slot');
    const cards = document.querySelectorAll('.component-card');
    const totalPriceEl = document.getElementById('total-price');
    const compatText = document.getElementById('compat-text');
    const compatIcon = document.getElementById('compat-icon');
    const clearBtn = document.getElementById('clear-build');

    let build = {};
    let total = 0;

    // Выбор компонента
    cards.forEach(card => {
        card.querySelector('.btn-add').addEventListener('click', function (e) {
            e.stopPropagation();
            const type = card.dataset.type;
            const name = card.dataset.name;
            const price = parseInt(card.dataset.price);
            const id = card.dataset.id;

            build[type] = { name, price, id, ...card.dataset };
            updateSlot(type, name, price);
            calculateTotal();
            checkCompatibility();
        });
    });

    // Очистка слота
    slots.forEach(slot => {
        const clear = slot.querySelector('.btn-clear');
        clear.addEventListener('click', function () {
            const type = slot.dataset.type;
            delete build[type];
            updateSlot(type, '—', 0);
            calculateTotal();
            checkCompatibility();
            clear.style.display = 'none';
        });
    });

    function updateSlot(type, name, price) {
        const slot = document.querySelector(`.component-slot[data-type="${type}"]`);
        slot.classList.toggle('selected', name !== '—');
        slot.querySelector('.selected-item').textContent = name;
        const clearBtn = slot.querySelector('.btn-clear');
        clearBtn.style.display = name !== '—' ? 'flex' : 'none';
    }

    function calculateTotal() {
        total = Object.values(build).reduce((sum, comp) => sum + comp.price, 0);
        totalPriceEl.textContent = total.toLocaleString() + ' ₽';
    }

    function checkCompatibility() {
        const cpu = build.cpu;
        const mobo = build.motherboard;

        if (!cpu || !mobo) {
            setCompat('warning', 'Выберите CPU и материнскую плату');
            return;
        }

        if (cpu.socket !== mobo.socket) {
            setCompat('error', `Несовместимый сокет: ${cpu.socket} ≠ ${mobo.socket}`);
        } else {
            setCompat('success', 'Совместимо!');
        }
    }

    function setCompat(status, text) {
        const statusEl = document.querySelector('.compatibility-status');
        compatText.textContent = text;
        compatIcon.className = status === 'success' ? 'fas fa-check-circle' :
            status === 'error' ? 'fas fa-times-circle' : 'fas fa-exclamation-triangle';
        statusEl.className = 'compatibility-status ' + (status === 'success' ? 'compat-ok' : '');
    }

    // Очистить всё
    clearBtn.addEventListener('click', () => {
        build = {};
        slots.forEach(slot => {
            slot.querySelector('.selected-item').textContent = '—';
            slot.classList.remove('selected');
            slot.querySelector('.btn-clear').style.display = 'none';
        });
        total = 0;
        totalPriceEl.textContent = '0 ₽';
        setCompat('warning', 'Выберите компоненты');
    });

    // Табы
    document.querySelectorAll('.tab-btn').forEach(btn => {
        btn.addEventListener('click', () => {
            document.querySelectorAll('.tab-btn').forEach(b => b.classList.remove('active'));
            btn.classList.add('active');

            const tab = btn.dataset.tab;
            cards.forEach(card => {
                card.style.display = card.dataset.type === tab ? 'flex' : 'none';
            });
        });
    });

    // Поиск
    document.getElementById('component-search').addEventListener('input', function (e) {
        const query = e.target.value.toLowerCase();
        cards.forEach(card => {
            const text = card.textContent.toLowerCase();
            card.style.display = text.includes(query) ? 'flex' : 'none';
        });
    });
});