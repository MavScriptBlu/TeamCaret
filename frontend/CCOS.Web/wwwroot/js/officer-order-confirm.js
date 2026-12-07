(function () {
    var dialog = document.getElementById('orderActionDialog');
    var title = document.getElementById('orderActionTitle');
    var message = document.getElementById('orderActionMessage');
    var disclaimer = document.getElementById('orderActionDisclaimer');
    var confirmButton = document.getElementById('confirmOrderAction');
    var dismissButton = document.getElementById('dismissOrderAction');

    if (!dialog || !title || !message || !disclaimer || !confirmButton || !dismissButton) return;

    var pendingForm = null;
    var opener = null;
    var highlightedCard = null;
    var highlightClass = null;

    function positionDialog(button) {
        var bounds = button.getBoundingClientRect();
        var margin = 16;
        var gap = 8;
        var left = Math.max(margin, Math.min(bounds.left, window.innerWidth - dialog.offsetWidth - margin));
        var top = bounds.bottom + gap;

        if (top + dialog.offsetHeight > window.innerHeight - margin) {
            top = bounds.top - dialog.offsetHeight - gap;
        }

        dialog.style.left = left + 'px';
        dialog.style.top = Math.max(margin, Math.min(top, window.innerHeight - dialog.offsetHeight - margin)) + 'px';
        dialog.style.transform = 'none';
    }

    document.addEventListener('click', function (event) {
        var button = event.target.closest('[data-order-action-button]');
        if (!button) return;

        var form = button.closest('form');
        var card = button.closest('.order-card');
        if (!form || !card) return;

        pendingForm = form;
        opener = button;
        highlightedCard = card;
        title.textContent = button.dataset.confirmTitle;
        message.textContent = button.dataset.confirmMessage;
        confirmButton.textContent = button.dataset.confirmText;
        disclaimer.hidden = button.dataset.confirmDisclaimer !== 'true';
        dialog.setAttribute('aria-describedby', disclaimer.hidden
            ? 'orderActionMessage'
            : 'orderActionMessage orderActionDisclaimer');

        // Only Cancel order is a warning, so only Cancel gets the red button and the red card
        // border. Mark paid and Mark picked up are normal steps, so they use the regular button.
        var isCancel = !disclaimer.hidden;
        confirmButton.classList.toggle('officer-delete', isCancel);
        confirmButton.classList.toggle('officer-pill', !isCancel);
        dialog.classList.toggle('is-action', !isCancel);
        highlightClass = isCancel ? 'is-delete-confirming' : 'is-action-confirming';
        card.classList.add(highlightClass);

        dialog.showModal();
        positionDialog(button);
        dismissButton.focus();
    });

    confirmButton.addEventListener('click', function () {
        if (!pendingForm || confirmButton.disabled) return;

        confirmButton.disabled = true;
        pendingForm.requestSubmit();
    });

    dismissButton.addEventListener('click', function () {
        dialog.close('cancel');
    });

    dialog.addEventListener('close', function () {
        if (highlightedCard && highlightClass) highlightedCard.classList.remove(highlightClass);

        var focusTarget = opener;
        pendingForm = null;
        opener = null;
        highlightedCard = null;
        highlightClass = null;
        confirmButton.disabled = false;
        dialog.style.left = '';
        dialog.style.top = '';
        dialog.style.transform = '';

        if (focusTarget && focusTarget.isConnected) focusTarget.focus();
    });
})();
