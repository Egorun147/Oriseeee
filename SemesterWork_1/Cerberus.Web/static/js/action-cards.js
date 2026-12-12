(() => {
    const dialog = document.getElementById('action-dialog');
    if (typeof dialog?.showModal !== 'function') return;

    const title = dialog.querySelector('h2');
    const image = dialog.querySelector('img');
    const details = document.getElementById('action-dialog-details');
    const rotate = dialog.querySelector('.action-dialog__rotate');
    let opener;

    document.getElementById('action-cards').addEventListener('click', event => {
        const link = event.target.closest('a[data-action-details]');
        if (!link || event.defaultPrevented || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;

        const template = document.getElementById('action-choice-' + link.dataset.actionDetails);
        if (!template) return;

        event.preventDefault();
        opener = link;
        image.src = link.href;
        image.alt = link.querySelector('img').alt;
        title.textContent = image.alt;
        rotate.setAttribute('aria-pressed', 'false');
        details.replaceChildren(template.content.cloneNode(true));
        dialog.showModal();
        dialog.scrollTop = 0;
    });

    rotate.addEventListener('click', () => {
        const turned = rotate.getAttribute('aria-pressed') === 'true';
        rotate.setAttribute('aria-pressed', String(!turned));
    });

    dialog.addEventListener('click', event => {
        if (event.target === dialog) dialog.close();
    });

    dialog.addEventListener('close', () => opener?.focus({ preventScroll: true }));
})();
