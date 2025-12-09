document.addEventListener('DOMContentLoaded', function () {
    // Поиск
    const searchInput = document.getElementById('forum-search');
    const threadCards = document.querySelectorAll('.thread-card');

    searchInput.addEventListener('input', function() {
        const query = this.value.toLowerCase();
        threadCards.forEach(card => {
            const title = card.querySelector('h3').textContent.toLowerCase();
            const content = card.querySelector('.thread-content p').textContent.toLowerCase();
            const tags = card.dataset.tags.toLowerCase();
            card.style.display = (title.includes(query) || content.includes(query) || tags.includes(query)) ? 'block' : 'none';
        });
    });

    // Фильтр по категориям
    const categoryButtons = document.querySelectorAll('.category-btn');
    categoryButtons.forEach(btn => {
        btn.addEventListener('click', function() {
            categoryButtons.forEach(b => b.classList.remove('active'));
            this.classList.add('active');

            const category = this.dataset.category;
            threadCards.forEach(card => {
                card.style.display = category === 'all' || card.dataset.category === category ? 'block' : 'none';
            });
        });
    });

    // Лайки
    const likeButtons = document.querySelectorAll('.btn-like');
    likeButtons.forEach(btn => {
        btn.addEventListener('click', function() {
            const likesSpan = this.parentElement.querySelector('.thread-likes');
            let likes = parseInt(likesSpan.textContent.match(/\d+/)[0]);
            if (this.classList.contains('liked')) {
                likes--;
                this.classList.remove('liked');
            } else {
                likes++;
                this.classList.add('liked');
            }
            likesSpan.innerHTML = `<i class="fas fa-heart"></i> ${likes}`;
            // Здесь можно отправить AJAX на сервер для сохранения лайка
        });
    });

    // Модальное окно создания темы
    const newThreadBtn = document.querySelector('.btn-new-thread');
    const modal = document.getElementById('create-thread-modal');
    const modalOverlay = document.getElementById('modal-overlay');
    const modalClose = document.querySelector('.modal-close');
    const threadForm = document.getElementById('create-thread-form');

    newThreadBtn.addEventListener('click', function(e) {
        e.preventDefault();
        modal.classList.add('show');
        modalOverlay.classList.add('show');
    });

    modalClose.addEventListener('click', closeModal);
    modalOverlay.addEventListener('click', closeModal);

    function closeModal() {
        modal.classList.remove('show');
        modalOverlay.classList.remove('show');
        threadForm.reset();
    }

    threadForm.addEventListener('submit', function(e) {
        e.preventDefault();
        const title = document.getElementById('thread-title').value;
        const category = document.getElementById('thread-category').value;
        const content = document.getElementById('thread-content').value;
        const tags = document.getElementById('thread-tags').value;

        // Имитация отправки на сервер
        console.log('Новая тема:', { title, category, content, tags });
        alert('Тема создана!');
        closeModal();

        // Реальная отправка через API
        /*
        fetch('/api/forum/threads', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ title, category, content, tags })
        }).then(res => res.json()).then(data => {
            console.log('Тема создана:', data);
            closeModal();
        });
        */
    });

    // API для загрузки тем
    function fetchThreads() {
        // Имитация API-запроса
        setTimeout(() => {
            console.log('Загрузка тем...');
            // fetch('/api/forum/threads') для реальных данных
        }, 1000);
    }

    fetchThreads();
});