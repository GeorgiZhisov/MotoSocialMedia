// Likes without reloading the page.
// The form still works without JavaScript (it posts and the page reloads).
document.addEventListener('submit', async (event) => {
    const form = event.target;
    if (!form.classList.contains('js-like-form')) {
        return;
    }

    event.preventDefault();
    const button = form.querySelector('button');
    button.disabled = true;

    try {
        // FormData includes the anti-forgery token from the hidden field
        const response = await fetch(form.action, {
            method: 'POST',
            body: new FormData(form),
            headers: { 'Accept': 'application/json' },
        });

        if (!response.ok) {
            form.submit();
            return;
        }

        const result = await response.json();
        form.querySelector('.js-like-count').textContent = result.count;
        button.classList.toggle('btn-danger', result.liked);
        button.classList.toggle('btn-outline-danger', !result.liked);
        button.setAttribute('aria-pressed', result.liked);
    } finally {
        button.disabled = false;
    }
});
