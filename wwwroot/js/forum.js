// Discussion page enhancements. Everything here is optional: without JavaScript the like/dislike
// buttons are ordinary form posts and video thumbnails are ordinary links.
(() => {
    // ---- Like / dislike without reloading the page
    document.addEventListener('submit', async event => {
        const form = event.target instanceof Element ? event.target.closest('form[data-react]') : null;
        if (!form) return;
        event.preventDefault();

        const submitter = event.submitter;
        const data = new FormData(form);
        if (submitter && submitter.name) data.set(submitter.name, submitter.value);
        form.classList.add('busy');
        try {
            const response = await fetch(form.action, {
                method: 'POST',
                body: data,
                credentials: 'same-origin',
                headers: {'X-Requested-With': 'XMLHttpRequest'}
            });
            const type = response.headers.get('content-type') || '';
            if (!response.ok || !type.includes('json')) throw new Error('Unexpected response');
            const result = await response.json();
            const like = form.querySelector('[data-count="like"]');
            const dislike = form.querySelector('[data-count="dislike"]');
            if (like) like.textContent = result.likes;
            if (dislike) dislike.textContent = result.dislikes;
            const likeButton = form.querySelector('.react-btn.like');
            const dislikeButton = form.querySelector('.react-btn.dislike');
            if (likeButton) likeButton.classList.toggle('active', result.mine === 1);
            if (dislikeButton) dislikeButton.classList.toggle('active', result.mine === -1);
        } catch (error) {
            // Fall back to a normal form post (the clicked button's value must be sent explicitly).
            const hidden = document.createElement('input');
            hidden.type = 'hidden';
            hidden.name = 'value';
            hidden.value = submitter && submitter.value ? submitter.value : '1';
            form.appendChild(hidden);
            form.submit();
        } finally {
            form.classList.remove('busy');
        }
    });

    // ---- Play a YouTube thumbnail in place (ctrl/cmd/middle click still opens YouTube in a new tab)
    document.addEventListener('click', event => {
        const link = event.target instanceof Element ? event.target.closest('a.rp-thumb[data-youtube]') : null;
        if (!link || event.ctrlKey || event.metaKey || event.shiftKey || event.button !== 0) return;
        const id = link.getAttribute('data-youtube');
        if (!id || !/^[A-Za-z0-9_-]{11}$/.test(id)) return;
        event.preventDefault();
        const frame = document.createElement('iframe');
        frame.src = 'https://www.youtube-nocookie.com/embed/' + id + '?autoplay=1&rel=0';
        frame.title = 'YouTube video player';
        frame.allow = 'accelerometer; autoplay; encrypted-media; picture-in-picture; fullscreen';
        frame.allowFullscreen = true;
        frame.referrerPolicy = 'strict-origin-when-cross-origin';
        const box = document.createElement('div');
        box.className = 'rp-embed';
        box.appendChild(frame);
        link.replaceWith(box);
    });
})();
