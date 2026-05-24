document.addEventListener("DOMContentLoaded", function () {
    const sliderWrappers = document.querySelectorAll(".slider-outer-wrapper");

    sliderWrappers.forEach(wrapper => {
        const container = wrapper.querySelector(".movie-slider-container");
        const prevBtn = wrapper.querySelector(".btn-slider-nav.prev");
        const nextBtn = wrapper.querySelector(".btn-slider-nav.next");

        if (!container || !prevBtn || !nextBtn) return;

        function getScrollAmount() {
            return container.clientWidth;
        }

        nextBtn.addEventListener("click", () => {
            container.scrollBy({ left: getScrollAmount(), behavior: "smooth" });
        });

        prevBtn.addEventListener("click", () => {
            container.scrollBy({ left: -getScrollAmount(), behavior: "smooth" });
        });

        const toggleButtons = () => {
            prevBtn.style.opacity = container.scrollLeft <= 5 ? "0" : "1";
            prevBtn.style.pointerEvents = container.scrollLeft <= 5 ? "none" : "auto";

            const maxScroll = container.scrollWidth - container.clientWidth;
            nextBtn.style.opacity = container.scrollLeft >= maxScroll - 5 ? "0" : "1";
            nextBtn.style.pointerEvents = container.scrollLeft >= maxScroll - 5 ? "none" : "auto";
        };

        container.addEventListener("scroll", toggleButtons);
        window.addEventListener("resize", toggleButtons);
        setTimeout(toggleButtons, 300);
    });
});

window.toggleFavoriteInline = function (buttonElement, movieId) {
    if (!buttonElement || !movieId) return;

    const icon = buttonElement.querySelector("i");
    const url = `/Movies/ToggleFavorite/${movieId}`;

    fetch(url, {
        method: "POST",
        headers: { "Content-Type": "application/x-www-form-urlencoded" }
    })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                if (data.isFavorite) {
                    icon.className = "bi bi-heart-fill text-danger fs-4 filter-drop shadow";
                } else {
                    icon.className = "bi bi-heart text-secondary fs-4 filter-drop shadow";
                }
            }
        })
        .catch(error => console.error("Помилка при перемиканні улюбленого:", error));
};

window.updateStatusInline = function (selectElement) {
    if (!selectElement) return;

    const movieId = selectElement.getAttribute("data-movie-id");
    const selectedStatus = selectElement.value;
    const url = "/Movies/UpdateStatus";

    const formData = new URLSearchParams();
    formData.append("id", movieId);
    formData.append("status", selectedStatus);

    fetch(url, {
        method: "POST",
        headers: { "Content-Type": "application/x-www-form-urlencoded" },
        body: formData
    })
        .then(response => response.json())
        .then(data => {
            if (!data.success) {
                alert(data.message || "Сталася помилка при оновленні статусу.");
            }
        })
        .catch(error => console.error("Помилка при оновленні статусу:", error));
};
window.addMovieToCollection = function (button) {
    if (!button) return;

    const tmdbId = button.getAttribute('data-tmdb-id');
    const type = button.getAttribute('data-type');
    const category = button.getAttribute('data-category');
    const animeId = button.getAttribute('data-anime-id');

    button.disabled = true;
    const originalHtml = button.innerHTML;
    button.innerHTML = '<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span> Додавання...';

    const params = new URLSearchParams();
    params.append('tmdbId', tmdbId);
    params.append('type', type);
    params.append('category', category);
    params.append('animeId', animeId);

    fetch('/Movies/ConfirmAdd', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/x-www-form-urlencoded'
        },
        body: params
    })
        .then(async res => {
            if (!res.ok) {
                const errorData = await res.json().catch(() => ({}));
                throw new Error(errorData.message || "Сервер повернув помилку: " + res.status);
            }
            return res.json();
        })
        .then(data => {
            if (data.success) {
                window.location.href = '/Movies/Index';
            } else {
                throw new Error(data.message || "Помилка додавання тайтлу на стороні сервера.");
            }
        })
        .catch(err => {
            console.error("Помилка при додаванні тайтлу:", err);

            showTopAlert(err.message || "Не вдалося додати тайтл до колекції.", "danger");

            button.disabled = false;
            button.innerHTML = originalHtml;
        });
};

function showTopAlert(message, type = 'danger') {
    const oldAlert = document.getElementById('custom-floating-alert');
    if (oldAlert) oldAlert.remove();

    const alertDiv = document.createElement('div');
    alertDiv.id = 'custom-floating-alert';
    alertDiv.className = `alert alert-${type} alert-dismissible fade show shadow-lg fw-bold text-center`;

    alertDiv.style.position = 'fixed';
    alertDiv.style.top = '25px';
    alertDiv.style.left = '50%';
    alertDiv.style.transform = 'translateX(-50%)';
    alertDiv.style.zIndex = '9999';
    alertDiv.style.minWidth = '320px';
    alertDiv.style.borderRadius = '50px';
    alertDiv.style.paddingLeft = '24px';
    alertDiv.style.paddingRight = '45px';
    alertDiv.style.border = 'none';

    alertDiv.innerHTML = `
        <i class="bi bi-exclamation-triangle-fill me-2"></i> ${message}
        <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Close" style="padding: 1.25rem;"></button>
    `;

    document.body.appendChild(alertDiv);

    setTimeout(() => {
        if (document.body.contains(alertDiv)) {
            alertDiv.classList.remove('show');
            setTimeout(() => alertDiv.remove(), 150);
        }
    }, 3500);
}

function updateSelectedCount() {
    const checkboxes = document.querySelectorAll('.title-checkbox:checked');
    const btn = document.getElementById('btn-add-selected');
    const countSpan = document.getElementById('selected-count');

    if (!btn || !countSpan) return;

    countSpan.innerText = checkboxes.length;

    if (checkboxes.length > 0) {
        btn.classList.remove('d-none');
    } else {
        btn.classList.add('d-none');
    }
}

// МАСОВЕ ДОБАВЛЕННЯ
async function addSelectedTitles(category) {
    const checkedBoxes = document.querySelectorAll('.title-checkbox:checked');
    const mainBtn = document.getElementById('btn-add-selected');

    if (!mainBtn || checkedBoxes.length === 0) return;

    mainBtn.disabled = true;
    mainBtn.innerHTML = `Додавання...`;

    const promises = Array.from(checkedBoxes).map(cb => {
        const card = cb.closest('.movie-search-card');
        const tmdbId = card.getAttribute('data-tmdb-id');

        let type = "movie";
        if (category === "tv") type = "tv";
        if (category === "anime") type = "anime";

        const params = new URLSearchParams();
        params.append('tmdbId', type === 'anime' ? '0' : tmdbId);
        params.append('type', type);
        params.append('category', category);
        if (type === 'anime') params.append('animeId', tmdbId);

        return fetch('/Movies/ConfirmAdd', {
            method: 'POST',
            body: params,
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' }
        });
    });

    // Чекаємо поки вся пачка запитів виконається
    await Promise.all(promises);

    window.location.href = '/Movies/Index';
}

// ОДИНОЧНЕ ДОБАВЛЕННЯ
function addSingleTitle(button, id, genre, category) {
    button.disabled = true;
    button.innerHTML = `Обробка...`;

    let type = "movie";
    if (genre === "Серіал" || category === "tv") type = "tv";
    if (genre === "Аніме" || category === "anime") type = "anime";

    const params = new URLSearchParams();
    params.append('tmdbId', type === 'anime' ? '0' : id);
    params.append('type', type);
    params.append('category', category);
    if (type === 'anime') params.append('animeId', id);

    fetch('/Movies/ConfirmAdd', {
        method: 'POST',
        body: params,
        headers: { 'Content-Type': 'application/x-www-form-urlencoded' }
    })
        .then(() => {
            window.location.href = '/Movies/Index';
        })
        .catch(() => {
            window.location.href = '/Movies/Index';
        });
}