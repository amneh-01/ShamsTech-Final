(function () {
    'use strict';
    const icons = {
        success: '<path d="m5 12 4 4L19 6"/>',
        error: '<path d="m6 6 12 12M18 6 6 18"/>',
        notice: '<path d="M12 8h.01M12 11v5"/>'
    };
    const titles = { success: 'Success', error: 'Something went wrong', notice: 'Notice' };
    let stack;
    function show(type, message, title) {
        type = Object.prototype.hasOwnProperty.call(icons, type) ? type : 'notice';
        if (!message || !String(message).trim()) return;
        if (!stack || !stack.isConnected) {
            stack = document.createElement('div');
            stack.className = 'customer-toast-stack';
            document.body.appendChild(stack);
        }
        const toast = document.createElement('div');
        toast.className = 'customer-toast customer-toast--' + type;
        toast.setAttribute('role', type === 'error' ? 'alert' : 'status');
        const icon = document.createElement('span');
        icon.className = 'customer-toast__icon';
        icon.setAttribute('aria-hidden', 'true');
        icon.innerHTML = '<svg viewBox="0 0 24 24">' + icons[type] + '</svg>';
        const content = document.createElement('div');
        content.className = 'customer-toast__content';
        const heading = document.createElement('p');
        heading.className = 'customer-toast__title';
        heading.textContent = title || titles[type];
        const body = document.createElement('p');
        body.className = 'customer-toast__message';
        body.textContent = String(message).trim();
        content.append(heading, body);
        const close = document.createElement('button');
        close.type = 'button';
        close.className = 'customer-toast__close';
        close.setAttribute('aria-label', 'Close notification');
        close.innerHTML = '<svg viewBox="0 0 24 24"><path d="m6 6 12 12M18 6 6 18"/></svg>';
        toast.append(icon, content, close);
        stack.appendChild(toast);
        const timer = window.setTimeout(() => toast.remove(), 3000);
        close.addEventListener('click', function () {
            window.clearTimeout(timer);
            toast.remove();
        });
    }
    window.CustomerToast = { show: show };

    function bindSource(source, type) {
        let last = '';
        function update() {
            const heading = source.querySelector('.payment-toast-content h4');
            const messageNode = source.querySelector('.payment-toast-content p, .equipment-toast-message');
            const message = (messageNode ? messageNode.textContent : source.textContent).trim();
            if (!message) { last = ''; return; }
            if (message === last) return;
            last = message;
            source.classList.add('customer-toast-source');
            source.setAttribute('aria-hidden', 'true');
            source.querySelectorAll('button, a, input').forEach(function (item) { item.tabIndex = -1; });
            const messageType = source.matches('.req-toast') && /\b(error|failed|unable|invalid|required|please select|please enter)\b/i.test(message)
                ? 'error' : type;
            show(messageType, message, heading ? heading.textContent.trim() : undefined);
        }
        update();
        new MutationObserver(update).observe(source, { childList: true, characterData: true, subtree: true });
    }
    function init() {
        document.querySelectorAll('[data-customer-toast], .request-success-alert, .offers-success-message, #pf-msg, .req-toast, #payment-toast, #equipment-toast, .validation-summary-errors').forEach(function (source) {
            const type = source.dataset.customerToast ||
                (source.matches('.request-success-alert, .offers-success-message, #payment-toast, #equipment-toast') ? 'success' :
                source.matches('.validation-summary-errors') ? 'error' : 'notice');
            bindSource(source, type);
        });
        document.addEventListener('invalid', function (event) {
            const field = event.target;
            if (!(field instanceof HTMLElement)) return;
            const form = field.form;
            if (form && form.dataset.customerInvalidToast === 'pending') return;
            if (form) {
                form.dataset.customerInvalidToast = 'pending';
                window.setTimeout(() => delete form.dataset.customerInvalidToast, 100);
            }
            show('error', field.validationMessage || 'Please check the required fields.');
        }, true);
    }
    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
}());
