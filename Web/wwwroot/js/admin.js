// ===============================================
//    ADMIN.JS - Логика админ-панели
// ===============================================

// API Base URL
const apiBase = '/api';

// ===============================================
//    ЗАГРУЗКА ССЫЛОК
// ===============================================
async function loadLinks() {
    try {
        const response = await fetch(`${apiBase}/links`);
        if (!response.ok) throw new Error(`HTTP ${response.status}`);

        const links = await response.json();

        // Обновляем статистику
        updateStats(links);

        // Рендерим таблицу
        renderLinksTable(links);

        // Настраиваем чекбоксы
        setupCheckboxHandlers();
    } catch (err) {
        console.error('Ошибка загрузки ссылок:', err);
        showError('Не удалось загрузить ссылки: ' + err.message);
    }
}

// ===============================================
//    ОБНОВЛЕНИЕ СТАТИСТИКИ
// ===============================================
function updateStats(links) {
    const totalLinks = links.length;
    const activeLinks = links.filter(l => l.isActive).length;

    document.getElementById('totalLinks').textContent = totalLinks;
    document.getElementById('activeLinks').textContent = activeLinks;

    // Обновляем время
    updateTime();
}

// ===============================================
//    РЕНДЕРИНГ ТАБЛИЦЫ ССЫЛОК
// ===============================================
function renderLinksTable(links) {
    const tbody = document.querySelector('#linksTable tbody');
    tbody.innerHTML = '';

    if (links.length === 0) {
        tbody.innerHTML = `
            <tr>
                <td colspan="6" style="text-align: center; padding: 2rem; color: #adadad;">
                    <i class="fas fa-inbox" style="font-size: 2rem; margin-bottom: 0.5rem;"></i>
                    <p>Нет ссылок. Добавьте первую!</p>
                </td>
            </tr>
        `;
        return;
    }

    links.forEach(link => {
        const row = document.createElement('tr');
        const shortId = link.id.toString().substring(0, 8);
        const date = new Date(link.createdAt).toLocaleDateString('ru-RU', {
            day: '2-digit',
            month: '2-digit',
            year: 'numeric'
        });

        // Экранируем URL для безопасности
        const safeUrl = escapeHtml(link.url);

        row.innerHTML = `
            <td><input type="checkbox" class="link-checkbox" data-id="${link.id}"></td>
            <td title="${link.id}">${shortId}...</td>
            <td style="max-width: 300px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap;" title="${safeUrl}">
                ${safeUrl}
            </td>
            <td class="${link.isActive ? 'status-active' : 'status-inactive'}">
                <i class="fas fa-${link.isActive ? 'check' : 'times'}-circle"></i>
                ${link.isActive ? 'Активна' : 'Неактивна'}
            </td>
            <td>${date}</td>
            <td style="white-space: nowrap;">
                <button class="btn btn-secondary" onclick="checkLink('${escapeQuotes(link.url)}')" title="Проверить">
                    <i class="fas fa-search"></i>
                </button>
                <button class="btn btn-primary" onclick='editLink("${link.id}", "${escapeQuotes(link.url)}", ${link.isActive})' title="Редактировать">
                    <i class="fas fa-edit"></i>
                </button>
                <button class="btn btn-danger" onclick="deleteLink('${link.id}')" title="Удалить">
                    <i class="fas fa-trash"></i>
                </button>
            </td>
        `;
        tbody.appendChild(row);
    });
}

// ===============================================
//    ЗАГРУЗКА КОМПОНЕНТОВ
// ===============================================
async function loadComponents() {
    try {
        const response = await fetch(`${apiBase}/shops`);
        if (!response.ok) throw new Error(`HTTP ${response.status}`);

        const components = await response.json();

        // Обновляем статистику
        document.getElementById('totalComponents').textContent = components.length;

        // Рендерим селект
        renderComponentsSelect(components);
    } catch (err) {
        console.error('Ошибка загрузки компонентов:', err);
        document.getElementById('totalComponents').textContent = '0';
    }
}

// ===============================================
//    РЕНДЕРИНГ СЕЛЕКТА КОМПОНЕНТОВ
// ===============================================
function renderComponentsSelect(components) {
    const select = document.getElementById('componentSelect');
    select.innerHTML = '<option value="">-- Выберите компонент --</option>';

    components.forEach(comp => {
        const option = document.createElement('option');
        option.value = comp.id;
        option.textContent = comp.name || comp.domain || 'Без названия';
        select.appendChild(option);
    });
}

// ===============================================
//    ОБРАБОТЧИК ВЫБОРА КОМПОНЕНТА
// ===============================================
document.addEventListener('DOMContentLoaded', () => {
    const componentSelect = document.getElementById('componentSelect');

    componentSelect.addEventListener('change', async (e) => {
        const id = e.target.value;
        const detailsDiv = document.getElementById('componentDetails');
        const dataDiv = document.getElementById('componentData');

        if (!id) {
            detailsDiv.style.display = 'none';
            return;
        }

        try {
            // Показываем загрузку
            dataDiv.textContent = 'Загрузка...';
            detailsDiv.style.display = 'block';

            const response = await fetch(`${apiBase}/shops/${id}`);
            if (!response.ok) throw new Error(`HTTP ${response.status}`);

            const component = await response.json();
            dataDiv.textContent = JSON.stringify(component, null, 2);
        } catch (err) {
            dataDiv.textContent = `Ошибка загрузки: ${err.message}`;
        }
    });
});

// ===============================================
//    ПРОВЕРКА ССЫЛКИ
// ===============================================
async function checkLink(url) {
    try {
        showNotification('Проверка ссылки...', 'info');

        const response = await fetch(url, {
            method: 'HEAD',
            mode: 'no-cors'
        });

        showNotification('Ссылка проверена', 'success');
    } catch (err) {
        showNotification(`Ошибка проверки: ${err.message}`, 'error');
    }
}

// ===============================================
//    РЕДАКТИРОВАНИЕ ССЫЛКИ
// ===============================================
function editLink(id, url, active) {
    document.getElementById('modalTitle').textContent = 'Редактировать Ссылку';
    document.getElementById('linkId').value = id;
    document.getElementById('urlInput').value = url;
    document.getElementById('activeSelect').value = active.toString();
    openModal();
}

// ===============================================
//    УДАЛЕНИЕ ССЫЛКИ
// ===============================================
async function deleteLink(id) {
    if (!confirm('Вы уверены, что хотите удалить эту ссылку?')) return;

    try {
        const response = await fetch(`${apiBase}/links/${id}`, {
            method: 'DELETE'
        });

        if (!response.ok) throw new Error(`HTTP ${response.status}`);

        showNotification('Ссылка успешно удалена', 'success');
        loadLinks();
    } catch (err) {
        showNotification(`Ошибка удаления: ${err.message}`, 'error');
    }
}

// ===============================================
//    МОДАЛЬНОЕ ОКНО
// ===============================================
function openModal() {
    document.getElementById('overlay').classList.add('show');
    document.getElementById('linkModal').classList.add('show');
}

function openAddModal() {
    document.getElementById('modalTitle').textContent = 'Добавить Ссылку';
    document.getElementById('linkForm').reset();
    document.getElementById('linkId').value = '';
    document.getElementById('urlError').textContent = '';
    openModal();
}

function closeModal() {
    document.getElementById('overlay').classList.remove('show');
    document.getElementById('linkModal').classList.remove('show');
    document.getElementById('urlError').textContent = '';
}

// ===============================================
//    ОТПРАВКА ФОРМЫ
// ===============================================
async function handleSubmit(e) {
    e.preventDefault();

    const id = document.getElementById('linkId').value;
    const url = document.getElementById('urlInput').value.trim();
    const isActive = document.getElementById('activeSelect').value === 'true';

    // Валидация URL
    if (!isValidUrl(url)) {
        document.getElementById('urlError').textContent = 'Введите корректный URL';
        return;
    }

    try {
        const method = id ? 'PUT' : 'POST';
        const endpoint = id ? `${apiBase}/links/${id}` : `${apiBase}/links`;

        const response = await fetch(endpoint, {
            method,
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ url, isActive })
        });

        if (!response.ok) {
            const error = await response.text();
            throw new Error(error || `HTTP ${response.status}`);
        }

        showNotification(
            id ? 'Ссылка успешно обновлена' : 'Ссылка успешно добавлена',
            'success'
        );

        closeModal();
        loadLinks();
    } catch (err) {
        document.getElementById('urlError').textContent = `Ошибка: ${err.message}`;
    }
}

// ===============================================
//    ЧЕКБОКСЫ
// ===============================================
function setupCheckboxHandlers() {
    const selectAll = document.getElementById('selectAll');
    const selectAllHeader = document.getElementById('selectAllHeader');
    const checkboxes = document.querySelectorAll('.link-checkbox');

    // Убираем старые обработчики
    const newSelectAll = selectAll.cloneNode(true);
    const newSelectAllHeader = selectAllHeader.cloneNode(true);
    selectAll.parentNode.replaceChild(newSelectAll, selectAll);
    selectAllHeader.parentNode.replaceChild(newSelectAllHeader, selectAllHeader);

    // Добавляем новые обработчики
    newSelectAll.addEventListener('change', () => {
        checkboxes.forEach(cb => cb.checked = newSelectAll.checked);
        newSelectAllHeader.checked = newSelectAll.checked;
    });

    newSelectAllHeader.addEventListener('change', () => {
        checkboxes.forEach(cb => cb.checked = newSelectAllHeader.checked);
        newSelectAll.checked = newSelectAllHeader.checked;
    });
}

// ===============================================
//    ОБНОВЛЕНИЕ ЧЕРЕЗ SCRAPER
// ===============================================
document.addEventListener('DOMContentLoaded', () => {
    const updateBtn = document.getElementById('updateScraperBtn');

    updateBtn.addEventListener('click', async () => {
        const checkboxes = document.querySelectorAll('.link-checkbox:checked');
        const ids = Array.from(checkboxes).map(cb => cb.dataset.id);

        if (ids.length === 0) {
            showNotification('Выберите хотя бы одну ссылку', 'warning');
            return;
        }

        if (!confirm(`Запустить обновление для ${ids.length} ссылок?`)) return;

        try {
            // Здесь добавьте вызов вашего scraper API
            // const response = await fetch(`${apiBase}/scraper/update`, {
            //     method: 'POST',
            //     headers: { 'Content-Type': 'application/json' },
            //     body: JSON.stringify({ ids })
            // });

            showNotification(`Запущено обновление для ${ids.length} ссылок`, 'success');
        } catch (err) {
            showNotification(`Ошибка: ${err.message}`, 'error');
        }
    });
});

// ===============================================
//    ОБНОВЛЕНИЕ ВРЕМЕНИ
// ===============================================
function updateTime() {
    const now = new Date();
    const timeString = now.toLocaleTimeString('ru-RU', {
        hour: '2-digit',
        minute: '2-digit'
    });

    const timeElement = document.getElementById('lastUpdate');
    if (timeElement) {
        timeElement.textContent = timeString;
    }
}

// ===============================================
//    УВЕДОМЛЕНИЯ
// ===============================================
function showNotification(message, type = 'info') {
    // Простой alert для начала
    // Можете заменить на более красивые уведомления
    alert(message);
}

function showError(message) {
    console.error(message);
    alert(message);
}

// ===============================================
//    УТИЛИТЫ
// ===============================================
function escapeHtml(text) {
    const div = document.createElement('div');
    div.textContent = text;
    return div.innerHTML;
}

function escapeQuotes(text) {
    return text.replace(/'/g, "\\'").replace(/"/g, '\\"');
}

function isValidUrl(string) {
    try {
        const url = new URL(string);
        return url.protocol === 'http:' || url.protocol === 'https:';
    } catch {
        return false;
    }
}

// ===============================================
//    ИНИЦИАЛИЗАЦИЯ
// ===============================================
document.addEventListener('DOMContentLoaded', () => {
    // Загружаем данные
    loadLinks();
    loadComponents();

    // Обновляем время
    updateTime();
    setInterval(updateTime, 60000); // Каждую минуту

    console.log('✅ Админ-панель инициализирована');
});