/*
// Базовый URL API
const apiBase = '/api/admin';

// Загрузка ссылок
async function loadLinks() {
    try {
        const response = await fetch(`${apiBase}/componentlinks`);
        if (!response.ok) throw new Error('Ошибка загрузки ссылок');
        const links = await response.json();
        const tbody = document.querySelector('#linksTable tbody');
        tbody.innerHTML = '';
        links.forEach(link => {
            const row = document.createElement('tr');
            row.innerHTML = `
                <td><input type="checkbox" class="link-checkbox" data-url="${link.url}"></td>
                <td>${link.id}</td>
                <td>${link.url}</td>
                <td class="${link.active ? 'status-active' : 'status-inactive'}">${link.active ? 'Да' : 'Нет'}</td>
                <td>
                    <button class="btn btn-secondary" onclick="checkLink('${link.url}')">Проверить</button>
                    <button class="btn btn-primary" onclick="editLink(${link.id}, '${link.url}', ${link.active})">Редактировать</button>
                    <button class="btn btn-danger" onclick="deleteLink(${link.id})">Удалить</button>
                </td>
            `;
            tbody.appendChild(row);
        });

        // Обработчики для чекбоксов
        setupCheckboxHandlers();
    } catch (err) {
        alert('Ошибка: ' + err.message);
    }
}

// Загрузка компонентов
async function loadComponents() {
    try {
        const response = await fetch(`${apiBase}/pccomponents`);
        if (!response.ok) throw new Error('Ошибка загрузки компонентов');
        const components = await response.json();
        const select = document.getElementById('componentSelect');
        select.innerHTML = '<option value="">Выберите компонент</option>';
        components.forEach(comp => {
            const option = document.createElement('option');
            option.value = comp.id;
            option.textContent = comp.model;
            select.appendChild(option);
        });
    } catch (err) {
        alert('Ошибка: ' + err.message);
    }
}

// Показ характеристик компонента
document.getElementById('componentSelect').addEventListener('change', async (e) => {
    const id = e.target.value;
    const div = document.getElementById('componentDetails');
    div.innerHTML = '';
    if (!id) return;

    try {
        const response = await fetch(`${apiBase}/pccomponents/${id}`);
        if (!response.ok) throw new Error('Ошибка загрузки компонента');
        const component = await response.json();
        div.innerHTML = `<pre>${JSON.stringify(component, null, 2)}</pre>`;
    } catch (err) {
        div.innerHTML = `<p class="text-danger">Ошибка: ${err.message}</p>`;
    }
});

// Проверка ссылки
async function checkLink(url) {
    try {
        const response = await fetch(`${apiBase}/checklink?url=${encodeURIComponent(url)}`);
        const result = await response.json();
        alert(result.success ? `Ссылка рабочая (${result.status})` : `Ошибка: ${result.error || result.status}`);
    } catch (err) {
        alert('Ошибка проверки: ' + err.message);
    }
}

// Запуск Scraper для обновления данных
document.getElementById('updateScraperBtn').addEventListener('click', async () => {
    const checkboxes = document.querySelectorAll('.link-checkbox:checked');
    const urls = Array.from(checkboxes).map(cb => cb.dataset.url);

    if (urls.length === 0) {
        alert('Выберите хотя бы одну ссылку');
        return;
    }

    try {
        const response = await fetch(`${apiBase}/scraper/update`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(urls)
        });
        if (!response.ok) throw new Error('Ошибка запуска Scraper');
        const result = await response.json();
        alert(result.message || 'Scraper запущен для обновления данных');
        loadComponents(); // Обновляем список компонентов после скраппинга
    } catch (err) {
        alert('Ошибка: ' + err.message);
    }
});

// Обработчик для "Выбрать все"
function setupCheckboxHandlers() {
    const selectAll = document.getElementById('selectAll');
    const selectAllHeader = document.getElementById('selectAllHeader');
    const checkboxes = document.querySelectorAll('.link-checkbox');

    selectAll.addEventListener('change', () => {
        checkboxes.forEach(cb => cb.checked = selectAll.checked);
        selectAllHeader.checked = selectAll.checked;
    });

    selectAllHeader.addEventListener('change', () => {
        checkboxes.forEach(cb => cb.checked = selectAllHeader.checked);
        selectAll.checked = selectAllHeader.checked;
    });
}

// Редактирование ссылки
function editLink(id, url, active) {
    document.getElementById('modalTitle').textContent = 'Редактировать Ссылку';
    document.getElementById('linkId').value = id;
    document.getElementById('urlInput').value = url;
    document.getElementById('activeSelect').value = active.toString();
    showModal();
}

// Удаление ссылки
async function deleteLink(id) {
    if (!confirm('Удалить ссылку?')) return;
    try {
        const response = await fetch(`${apiBase}/componentlinks/${id}`, {
            method: 'DELETE'
        });
        if (!response.ok) throw new Error('Ошибка удаления');
        alert('Ссылка удалена');
        loadLinks();
    } catch (err) {
        alert('Ошибка: ' + err.message);
    }
}

// Показ/скрытие модалки
function showModal() {
    document.getElementById('overlay').classList.add('show');
    document.getElementById('linkModal').classList.add('show');
}
function hideModal() {
    document.getElementById('overlay').classList.remove('show');
    document.getElementById('linkModal').classList.remove('show');
    document.getElementById('urlError').textContent = '';
}

// Сабмит формы
document.getElementById('linkForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    const id = document.getElementById('linkId').value;
    const url = document.getElementById('urlInput').value;
    const active = document.getElementById('activeSelect').value === 'true';

    if (!url.match(/^https?:\/\/.+/)) {
        document.getElementById('urlError').textContent = 'Введите корректный URL';
        return;
    }

    try {
        const method = id ? 'PUT' : 'POST';
        const endpoint = id ? `${apiBase}/componentlinks/${id}` : `${apiBase}/componentlinks`;
        const response = await fetch(endpoint, {
            method,
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ id, url, active })
        });
        if (!response.ok) throw new Error('Ошибка сохранения');
        alert(id ? 'Ссылка обновлена' : 'Ссылка добавлена');
        hideModal();
        loadLinks();
    } catch (err) {
        document.getElementById('urlError').textContent = 'Ошибка: ' + err.message;
    }
});

// Добавление ссылки
document.getElementById('addLinkBtn').addEventListener('click', () => {
    document.getElementById('modalTitle').textContent = 'Добавить Ссылку';
    document.getElementById('linkId').value = '';
    document.getElementById('urlInput').value = '';
    document.getElementById('activeSelect').value = 'true';
    showModal();
});

document.getElementById('closeModal').addEventListener('click', hideModal);
document.getElementById('overlay').addEventListener('click', hideModal);

// Инициализация
loadLinks();
loadComponents();*/
